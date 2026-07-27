# A3 学习系统

基于 LLM 的多 Agent 学习辅助系统，支持动画生成、思维导图、出题批改、学生画像等功能。

## 功能

| 功能 | 说明 |
|------|------|
| 图表生成 | 饼图、柱状图、流程图、思维导图（Mermaid → PNG） |
| 动画生成 | 算法执行演示、数学概念动画（Manim → MP4） |
| 出题/批改 | 自动生成练习题、试卷，批改答案并添加解析 |
| 学生画像 | 10 题选择题评估，生成 JSON 画像报告 |
| RAG 知识库 | 向量化文档检索（BGE 模型 + SQLite Vec） |
| 身份管理 | MySQL 学生身份验证，资源按学号隔离 |

## 环境要求

| 组件 | 版本 | 说明 |
|------|------|------|
| .NET SDK | 10.0 | 运行时框架 |
| Node.js | ≥18 | Mermaid CLI 的运行环境 |
| Python | ≥3.10 | Manim 动画渲染（pip 安装即可） |
| MySQL | ≥8.0 | 学生身份数据库 |

### 安装外部工具

**Mermaid CLI**（将 .mmd 文件渲染为 PNG 图片）：

```bash
npm install -g @mermaid-js/mermaid-cli

# 验证
mmdc --version
```

**Manim**（生成数学/算法动画视频）：

```bash
pip install manim

# 验证
manim --version
```

### 修改硬编码路径

项目中有 **一处** 外部工具的路径需要根据你的实际环境修改：

**`tools/localCommand/MermaidOutput.cs`** — Node.js 和 mermaid-cli 路径（第 24-25 行）：

```csharp
FileName = @"你的Node.js路径\node.exe",
Arguments = $"\"你的mermaid-cli路径\\src\\cli.js\" -i \"{mmdFile}\" -o \"{outputPath}\"",
```

> Manim 已改为 `python -m manim` 调用，只要 `python` 在 PATH 中且 manim 已 pip 安装即可，无需额外配置。

## 快速开始

### 1. 配置密钥

使用 .NET User Secrets 存储敏感信息（API Key、数据库密码等），**不会提交到 Git**：

```bash
# DeepSeek API 配置
dotnet user-secrets set "defaultAgent_api_key" "你的DeepSeek API Key"
dotnet user-secrets set "defaultAgent_endPoint" "https://api.deepseek.com/v1"
dotnet user-secrets set "default_fast_model" "deepseek-chat"
dotnet user-secrets set "default_think_model" "deepseek-reasoner"

# MySQL 配置
dotnet user-secrets set "mysql:host" "localhost"
dotnet user-secrets set "mysql:port" "3306"
dotnet user-secrets set "mysql:user" "root"
dotnet user-secrets set "mysql:password" "你的MySQL密码"
dotnet user-secrets set "mysql:database" "a3_student"

# 验证配置
dotnet user-secrets list
```

### 2. 初始化数据库

```sql
CREATE DATABASE a3_student;
USE a3_student;

CREATE TABLE student (
    studentId VARCHAR(20) PRIMARY KEY,
    name VARCHAR(50) NOT NULL
);

-- 插入测试学生
INSERT INTO student VALUES ('2312010118', '张三');
```

### 3. 下载 BGE 模型

RAG 检索需要 BGE-Large-ZH-v1.5 模型。从 HuggingFace 下载所有文件到 `resources/bge-large-zh-v1.5/`：

| 文件 | 下载地址 |
|------|----------|
| model.onnx | https://huggingface.co/BAAI/bge-large-zh-v1.5/resolve/main/model.onnx |
| vocab.txt | https://huggingface.co/BAAI/bge-large-zh-v1.5/resolve/main/vocab.txt |
| tokenizer.json | https://huggingface.co/BAAI/bge-large-zh-v1.5/resolve/main/tokenizer.json |
| tokenizer_config.json | https://huggingface.co/BAAI/bge-large-zh-v1.5/resolve/main/tokenizer_config.json |
| config.json | https://huggingface.co/BAAI/bge-large-zh-v1.5/resolve/main/config.json |
| 其他配置文件 | 同上仓库路径 |

> 完整文件列表见 [HuggingFace 仓库](https://huggingface.co/BAAI/bge-large-zh-v1.5/tree/main)

### 4. 构建与运行

```bash
# 还原依赖
dotnet restore

# 运行
dotnet run
```

程序启动流程：
1. 输入学号登录（密码输入不回显）
2. 选择「从历史会话继续」或「开始新会话」
3. 进入对话模式，发送学习任务指令

### 5. 使用示例

```
(User) > 生成二叉树的思维导图
(User) > 生成快速排序动画
(User) > 出10道数据结构选择题
(User) > 搜索一下我的笔记里关于排序算法的资料
```

## 项目结构

```
A3/
├── agent/                   # Agent 定义
│   ├── AgentBase.cs         # Agent 基类（构建、配置、运行）
│   ├── ChatMain.cs          # 总调度 Agent（Orchestrator）
│   ├── AgentExam.cs         # 出题/批改 Agent
│   ├── MermaidAgent.cs      # 图表生成 Agent（Mermaid）
│   ├── PythonAnimation.cs   # 动画生成 Agent（Manim）
│   ├── ImageAgent.cs        # 学生画像 Agent（10题问答）
│   └── ImageMain.cs         # 画像子 Agent 入口
├── tools/
│   ├── fileOperation/       # 文件读写、目录管理
│   │   ├── FileOperation.cs # 资源目录解析、文件创建/写入
│   │   └── FileContent.cs   # 文件内容操作
│   ├── localCommand/        # 外部命令调用
│   │   ├── MermaidOutput.cs # mmdc 渲染（需改 Node.js 路径）
│   │   └── AnimationCommand.cs # manim 渲染（需改 Conda 路径）
│   └── terminal/            # 终端操作
├── middleware/              # 中间件（日志记录、异步消息队列）
├── rag/                    # RAG 向量检索
│   ├── GenerateRag.cs      # 文档索引构建
│   ├── DocRag.cs           # 文档读取
│   ├── Read.cs             # 向量检索查询
│   └── Write.cs            # 写入知识库
├── tasks/                  # 异步任务队列（AsyncChannel）
├── Identify/               # MySQL 身份验证
│   ├── IdentifyStudent.cs  # 学生查询
│   └── SqlConnect.cs       # 数据库连接封装
├── dto/                    # 数据传输对象
├── resources/              # 运行时资源
│   ├── bge-large-zh-v1.5/  # BGE 模型（需自行下载）
│   ├── video/{学号}/       # 生成的动画视频
│   ├── mermaidGraph/{学号}/ # 生成的图表 PNG
│   ├── mermaidSource/{学号}/# Mermaid 源码 .mmd
│   ├── pythonSource/{学号}/ # Manim 源码 .py
│   ├── exam/{学号}/        # 生成的试卷
│   └── studentImage/{学号}/# 学生画像报告
├── memory/                 # 会话记录（按学号隔离）
│   ├── session/{学号}/     # 完整会话序列化数据
│   └── summary/{学号}/     # 会话摘要
├── Program.cs              # 入口（身份验证 + Agent 启动）
├── A3.csproj               # 项目文件
├── .gitignore
└── README.md
```

## 生成文件位置

所有生成文件按学号隔离，存放在以下路径：

| 类型 | 路径 |
|------|------|
| 思维导图 PNG | `resources/mermaidGraph/{学号}/` |
| 动画视频 | `resources/video/{学号}/` |
| 练习题/试卷 | `resources/exam/{学号}/` |
| 学生画像 | `resources/studentImage/{学号}/` |
| 会话存档 | `memory/session/{学号}/` |
| 会话摘要 | `memory/summary/{学号}/` |
| RAG 数据库 | `rag_A3.db`（项目根目录，首次启动自动创建） |

## License

MIT
