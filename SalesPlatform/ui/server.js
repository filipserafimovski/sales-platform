import { createServer } from "node:http";
import { readFile } from "node:fs/promises";
import { existsSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const HOST = process.env.HOST || "127.0.0.1";
const PORT = Number(process.env.PORT || 5173);
const DIST_DIR = path.join(__dirname, "dist");
const apiProxyUrl = getConfigValue("INTERNAL_API_PROXY_URL", "http://api:8080");

const MIME_TYPES = {
  ".css": "text/css; charset=utf-8",
  ".html": "text/html; charset=utf-8",
  ".ico": "image/x-icon",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".js": "application/javascript; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".png": "image/png",
  ".svg": "image/svg+xml; charset=utf-8",
  ".webp": "image/webp",
};

function readEnvFile() {
  const envPath = path.join(__dirname, ".env");
  if (!existsSync(envPath)) {
    return {};
  }

  const values = {};
  const raw = readFileSync(envPath, "utf8");

  for (const line of raw.split(/\r?\n/)) {
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith("#")) {
      continue;
    }

    const separatorIndex = trimmed.indexOf("=");
    if (separatorIndex <= 0) {
      continue;
    }

    const key = trimmed.slice(0, separatorIndex).trim();
    const value = trimmed.slice(separatorIndex + 1).trim();
    values[key] = value;
  }

  return values;
}

function getConfigValue(key, fallback) {
  const runtimeValue = process.env[key]?.trim();
  if (runtimeValue) {
    return runtimeValue;
  }

  const fileValue = readEnvFile()[key]?.trim();
  if (fileValue) {
    return fileValue;
  }

  return fallback;
}

async function serveFile(response, filePath) {
  const ext = path.extname(filePath);
  const mimeType = MIME_TYPES[ext] ?? "application/octet-stream";
  const body = await readFile(filePath);
  response.writeHead(200, { "Content-Type": mimeType });
  response.end(body);
}

async function readRequestBody(request) {
  const chunks = [];

  for await (const chunk of request) {
    chunks.push(chunk);
  }

  if (chunks.length === 0) {
    return undefined;
  }

  return Buffer.concat(chunks);
}

function copyHeaders(headers) {
  const nextHeaders = new Headers();

  for (const [key, value] of Object.entries(headers)) {
    if (Array.isArray(value)) {
      for (const item of value) {
        nextHeaders.append(key, item);
      }

      continue;
    }

    if (value != null) {
      nextHeaders.set(key, value);
    }
  }

  return nextHeaders;
}

async function proxyApiRequest(request, response, url) {
  const targetUrl = new URL(url.pathname + url.search, apiProxyUrl);
  const body = await readRequestBody(request);
  const headers = copyHeaders(request.headers);

  headers.set("host", targetUrl.host);

  const upstreamResponse = await fetch(targetUrl, {
    body,
    duplex: body ? "half" : undefined,
    headers,
    method: request.method,
    redirect: "manual",
  });

  const responseHeaders = {};
  upstreamResponse.headers.forEach((value, key) => {
    responseHeaders[key] = value;
  });

  const setCookie = upstreamResponse.headers.getSetCookie?.() || [];
  if (setCookie.length > 0) {
    responseHeaders["set-cookie"] = setCookie;
  }

  response.writeHead(upstreamResponse.status, responseHeaders);

  if (upstreamResponse.body) {
    for await (const chunk of upstreamResponse.body) {
      response.write(chunk);
    }
  }

  response.end();
}

const server = createServer(async (request, response) => {
  try {
    const url = new URL(request.url ?? "/", `http://${HOST}:${PORT}`);
    const pathname = url.pathname;

    if (pathname === "/health") {
      response.writeHead(200, { "Content-Type": "text/plain; charset=utf-8" });
      response.end("OK");
      return;
    }

    if (pathname === "/app-config.js") {
      const config = {
        apiUrl: getConfigValue("VITE_API_URL", "/api"),
        turnstileSiteKey: getConfigValue("VITE_TURNSTILE_SITE_KEY", ""),
      };

      response.writeHead(200, {
        "Content-Type": "application/javascript; charset=utf-8",
      });
      response.end(`window.__APP_CONFIG__ = ${JSON.stringify(config, null, 2)};`);
      return;
    }

    if (pathname.startsWith("/api/")) {
      await proxyApiRequest(request, response, url);
      return;
    }

    const requestedPath =
      pathname === "/"
        ? path.join(DIST_DIR, "index.html")
        : path.join(DIST_DIR, pathname.replace(/^\/+/, ""));

    if (requestedPath.startsWith(DIST_DIR) && existsSync(requestedPath)) {
      await serveFile(response, requestedPath);
      return;
    }

    await serveFile(response, path.join(DIST_DIR, "index.html"));
  } catch (error) {
    response.writeHead(500, { "Content-Type": "text/plain; charset=utf-8" });
    response.end(`UI server error: ${error instanceof Error ? error.message : "Unknown error"}`);
  }
});

server.listen(PORT, HOST, () => {
  console.log(`Sales Platform UI running at http://${HOST}:${PORT}`);
});
