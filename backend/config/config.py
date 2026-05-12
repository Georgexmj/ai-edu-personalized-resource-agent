import os
from dotenv import load_dotenv

load_dotenv()

# ========== 讯飞星火配置（推荐 HTTP 方式）==========
SPARK_API_KEY = os.getenv("SPARK_API_KEY", "7bb7e7448802eba4235dd0911b56ef44")               # 你的 HTTP API Key
# 基础 URL（不要包含 /chat/completions，ChatOpenAI 会自动拼接）
SPARK_API_URL = os.getenv("SPARK_API_URL", "https://spark-api-open.xf-yun.com/v2.1")

# 如果仍想保留 WebSocket 方式作为备用，可以额外配置以下变量（非必须）
SPARK_APP_ID = os.getenv("SPARK_APP_ID", "5f8ff714")
SPARK_API_SECRET = os.getenv("SPARK_API_SECRET", "MGI4NTIwYjliZTRmYzEwYWJjODFjMDU2")

# ========== DeepSeek 配置 ==========
DEEPSEEK_API_KEY = os.getenv("DEEPSEEK_API_KEY", "sk-4df325dde7e7448802eba4235dd0911b56ef44")
DEEPSEEK_API_URL = os.getenv("DEEPSEEK_API_URL", "https://api.deepseek.com/v1")

# ========== 系统配置 ==========
DEFAULT_LLM = os.getenv("DEFAULT_LLM", "deepseek")   # 可选 "spark" 或 "deepseek"
ENVIRONMENT = os.getenv("ENVIRONMENT", "development")
CHROMA_PERSIST_DIRECTORY = os.getenv("CHROMA_PERSIST_DIRECTORY", "/app/chroma_db")
KNOWLEDGE_BASE_PATH = os.getenv("KNOWLEDGE_BASE_PATH", "./knowledge_base/computer_network")

# 学生画像维度
PROFILE_DIMENSIONS = [
    "knowledge_base",
    "learning_goal",
    "cognitive_style",
    "weak_points",
    "learning_habit",
    "preferred_format",
    "learning_progress",
    "interest_direction"
]
