# 第一阶段：构建前端
FROM node:20-alpine AS builder

WORKDIR /app

COPY package.json ./
RUN npm install

# 复制源码并构建
COPY . .
RUN npm run build

# 第二阶段：Nginx部署
FROM nginx:alpine

# 复制构建产物
COPY --from=builder /app/dist /usr/share/nginx/html

# 复制Nginx配置（解决前端路由问题）
COPY nginx.conf /etc/nginx/conf.d/default.conf

# 暴露端口
EXPOSE 80

# 启动Nginx
CMD ["nginx", "-g", "daemon off;"]