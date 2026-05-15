# 第一阶段：构建前端
FROM node:20-slim AS builder

WORKDIR /app

COPY package.json ./

RUN npm install

COPY . .

RUN npm run build

# 第二阶段：Nginx 部署
FROM nginx:alpine

# 复制构建产物
COPY --from=builder /app/dist /usr/share/nginx/html

# 如果存在自定义 nginx 配置，则复制（请确保 nginx.conf 文件存在于同一目录）
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]