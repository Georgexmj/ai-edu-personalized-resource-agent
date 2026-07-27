# A3 学习系统

基于多 Agent 架构的智能学习助手平台，支持 Chat 对话、题目生成、试卷批改、动画演示、知识库检索 (RAG)、思维导图生成等功能。

## 技术栈

| 层       | 技术                                        |
| -------- | ------------------------------------------- |
| 后端     | .NET 10.0 ASP.NET Web API                   |
| 前端     | Vue 3 + TypeScript + Vite + TailwindCSS     |
| AI       | DeepSeek API（多 Agent 编排）               |
| 数据库   | MySQL（学生认证）、SQLite（向量知识库 RAG） |
| 嵌入模型 | bge-large-zh-v1.5 (ONNX)                    |
| 动画     | Python + Manim                              |

## 环境要求

- **.NET 10.0 SDK** — [下载](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Node.js 18+** — [下载](https://nodejs.org/)
- **MySQL 8.0+** — 用于学生身份认证
- **Python 3.10+** — 用于动画生成
- **DeepSeek API Key** — [获取](https://platform.deepseek.com/)

> **Python 依赖安装**：不需要 conda，系统 Python 即可。动画功能会优先检测 conda，没有则使用系统 `manim` 命令。
> ```bash
> pip install manim numpy
> ```
> 如果速度慢可加国内镜像：`pip install manim numpy -i https://pypi.tuna.tsinghua.edu.cn/simple`

## 快速开始

### 1. 克隆项目

```bash
git clone <repo-url>
cd A3
```

### 2. 前端安装依赖

```bash
cd frontend
npm install
```

### 3. 配置 MySQL

创建学生认证表：

```sql
CREATE DATABASE a3;
USE a3;

CREATE TABLE student (
    studentId VARCHAR(20) PRIMARY KEY,
    name VARCHAR(50) NOT NULL
);

INSERT INTO student (studentId, name) VALUES ('2312010118', '张三');
```

### 4. 配置后端密钥

使用 .NET User Secrets 存储敏感信息（避免提交到 Git）：

```bash
# 在项目根目录 A3/ 下执行
dotnet user-secrets init

# DeepSeek API 配置
dotnet user-secrets set "deepseek:apiKey" "sk-your-api-key"
dotnet user-secrets set "deepseek:endpoint" "https://api.deepseek.com/v1"

# MySQL 配置
dotnet user-secrets set "mysql:host" "localhost"
dotnet user-secrets set "mysql:port" "3306"
dotnet user-secrets set "mysql:user" "root"
dotnet user-secrets set "mysql:password" "your-password"
dotnet user-secrets set "mysql:database" "a3"

# Auth 密钥（生产环境请更换）
dotnet user-secrets set "auth:secret" "A3-DEFAULT-SECRET-KEY-CHANGE-ME"
```

### 5. 下载 RAG 嵌入模型

将 [bge-large-zh-v1.5](https://huggingface.co/BAAI/bge-large-zh-v1.5/tree/main/onnx) 的 ONNX 版本下载到 `resources/bge-large-zh-v1.5/` 目录：

```
resources/bge-large-zh-v1.5/
├── model.onnx
├── config.json
├── tokenizer.json
├── vocab.txt
├── special_tokens_map.json
├── tokenizer_config.json
├── config_sentence_transformers.json
├── sentence_bert_config.json
└── 1_Pooling/
    └── config.json
```

> 可使用 HuggingFace 镜像站加速：`huggingface-cli download BAAI/bge-large-zh-v1.5 --local-dir resources/bge-large-zh-v1.5/`

### 6. 启动服务

**启动后端**（项目根目录 `A3/`）：

```bash
dotnet run
```

后端运行在 `https://localhost:3000`。

**启动前端**（`frontend/` 目录，新开终端）：

```bash
cd frontend
npm run dev
```

前端运行在 `http://localhost:5173`，API 请求通过 Vite 代理转发到后端。

### 7. 访问系统

打开浏览器访问 `http://localhost:5173`，输入学号登录即可使用。

## 项目结构

```
A3/
├── A3.csproj              # .NET 项目文件
├── Program.cs             # 入口 & API 路由
├── agent/                 # Agent 实现（Chat / 考试 / 画像 / Mermaid / 动画）
├── Identify/              # 学生认证（MySQL）
├── middleware/            # 运行时配置（API Key 热加载）
├── dto/                   # 数据传输对象
├── rag/                   # RAG 知识库（读/写/检索）
├── tools/                 # 工具模块（文件操作 / 终端 / Mermaid 输出）
├── tasks/                 # 后台异步任务通道
├── startAgent/            # Agent 总调度入口
├── resources/             # 运行时生成的资源（不入库）
│   └── bge-large-zh-v1.5/ # 嵌入模型（需手动下载）
├── media/                 # 媒体输出（视频、SVG 等）
├── memory/                # 会话记忆持久化
├── frontend/              # Vue 3 前端
│   ├── src/
│   │   ├── views/         # 页面组件
│   │   ├── components/    # 通用组件
│   │   ├── stores/        # Pinia 状态管理
│   │   ├── api/           # API 请求封装
│   │   └── router/        # 路由配置
│   └── ...
└── docs/                  # 设计文档
```

## API 概览

| 端点                         | 方法 | 说明                  |
| ---------------------------- | ---- | --------------------- |
| `/api/health`              | GET  | 健康检查              |
| `/api/auth/login`          | POST | 学号登录              |
| `/api/auth/logout`         | POST | 退出登录              |
| `/api/config/status`       | GET  | 查看 API 配置状态     |
| `/api/config/set`          | POST | 设置 DeepSeek API Key |
| `/api/chat/start`          | POST | 开始新对话            |
| `/api/chat/message`        | POST | 发送消息              |
| `/api/chat/message-stream` | POST | 流式消息（SSE）       |
| `/api/chat/end`            | POST | 结束对话              |
| `/api/chat/history`        | GET  | 历史会话列表          |
| `/api/chat/file-stream`    | GET  | 文件推送（SSE）       |
| `/api/chat/pending-files`  | GET  | 轮询待推送文件        |
| `/api/image/start`         | POST | 开始学生画像          |
| `/api/image/answer`        | POST | 回答画像问题          |
| `/api/image/save`          | POST | 保存画像结果          |
| `/api/image/load`          | GET  | 加载画像结果          |
| `/api/exam/upload`         | POST | 提交考试文件          |
| `/api/files/download`      | GET  | 文件下载              |

## License

Private
