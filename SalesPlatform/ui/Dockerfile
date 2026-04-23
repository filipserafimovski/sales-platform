FROM node:22-alpine AS build

WORKDIR /app

COPY SalesPlatform/ui/package.json ./
COPY SalesPlatform/ui/package-lock.json ./

RUN npm ci

COPY SalesPlatform/ui/index.html ./
COPY SalesPlatform/ui/server.js ./
COPY SalesPlatform/ui/src ./src
COPY SalesPlatform/ui/public ./public
COPY SalesPlatform/ui/vite.config.js ./

RUN npm run build

FROM node:22-alpine

WORKDIR /app

COPY SalesPlatform/ui/package.json ./
COPY SalesPlatform/ui/package-lock.json ./
RUN npm ci --omit=dev

COPY --from=build /app/dist ./dist
COPY --from=build /app/server.js ./

ENV HOST=0.0.0.0
ENV PORT=5173

EXPOSE 5173

CMD ["node", "server.js"]
