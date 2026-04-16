FROM node:22-alpine

WORKDIR /app

COPY SalesPlatform/ui/package.json ./
COPY SalesPlatform/ui/server.js ./
COPY SalesPlatform/ui/index.html ./
COPY SalesPlatform/ui/styles.css ./
COPY SalesPlatform/ui/app ./app

ENV HOST=0.0.0.0
ENV PORT=5173

EXPOSE 5173

CMD ["node", "server.js"]
