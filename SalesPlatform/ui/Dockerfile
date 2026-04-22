FROM node:22-alpine AS build

WORKDIR /app

COPY SalesPlatform/ui/package.json ./

RUN npm install

COPY SalesPlatform/ui/index.html ./
COPY SalesPlatform/ui/server.js ./
COPY SalesPlatform/ui/.env ./
COPY SalesPlatform/ui/src ./src
COPY SalesPlatform/ui/public ./public
COPY SalesPlatform/ui/vite.config.js ./

RUN npm run build

FROM node:22-alpine

WORKDIR /app

COPY SalesPlatform/ui/package.json ./
RUN npm install --omit=dev

COPY --from=build /app/dist ./dist
COPY --from=build /app/server.js ./
COPY --from=build /app/.env ./

ENV HOST=0.0.0.0
ENV PORT=5173

EXPOSE 5173

CMD ["node", "server.js"]
