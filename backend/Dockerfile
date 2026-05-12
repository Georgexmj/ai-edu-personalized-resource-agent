# 第一阶段：构建依赖
FROM python:3.11-slim AS builder

WORKDIR /app

# 安装系统依赖（编译用）
RUN apt-get update && apt-get install -y --no-install-recommends \
    gcc g++ make \
    && rm -rf /var/lib/apt/lists/*

# 先复制依赖文件，利用Docker缓存
COPY requirements.txt .
RUN pip wheel --no-cache-dir --no-deps --wheel-dir /app/wheels -r requirements.txt

# 第二阶段：运行时镜像
FROM python:3.11-slim

WORKDIR /app

# 安装运行时系统依赖
RUN apt-get update && apt-get install -y --no-install-recommends \
    libgomp1 \
    && rm -rf /var/lib/apt/lists/*

# 从构建阶段复制预编译的依赖
COPY --from=builder /app/wheels /wheels
RUN pip install --no-cache /wheels/*

# 复制后端代码
COPY . .

# 创建非root用户（安全要求）
RUN useradd -m appuser
RUN mkdir -p /app/chroma_db /app/knowledge_db
RUN chown -R appuser:appuser /app
USER appuser

# 暴露端口
EXPOSE 8000

# 启动命令
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000", "--workers", "2"]