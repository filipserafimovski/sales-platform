import { createServer } from "node:http";
import { readFile } from "node:fs/promises";
import { existsSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const HOST = process.env.HOST || "127.0.0.1";
const PORT = Number(process.env.PORT || 5173);
const DIST_DIR = path.join(__dirname, "dist");

const MIME_TYPES = {
  ".css": "text/css; charset=utf-8",
  ".html": "text/html; charset=utf-8",
  ".ico": "image/x-icon",
  ".js": "application/javascript; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".svg": "image/svg+xml; charset=utf-8",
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
        apiUrl: getConfigValue("VITE_API_URL", "http://localhost:5000/api"),
      };

      response.writeHead(200, {
        "Content-Type": "application/javascript; charset=utf-8",
      });
      response.end(`window.__APP_CONFIG__ = ${JSON.stringify(config, null, 2)};`);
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
