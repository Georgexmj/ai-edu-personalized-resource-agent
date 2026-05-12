# LLM工厂类，支持多种LLM提供商
from langchain_openai import ChatOpenAI
from langchain_core.messages import ChatMessage
from config import (
    DEEPSEEK_API_KEY,
    DEEPSEEK_API_URL,
    SPARK_APP_ID,
    SPARK_API_KEY,
    SPARK_API_SECRET,
    SPARK_API_URL,
    DEFAULT_LLM
)

# 模拟LLM用于演示
class MockLLM:
    """模拟LLM，用于没有真实API key时的演示"""
    def invoke(self, messages):
        # 支持两种格式：字典列表或带有content属性的对象列表
        if not messages:
            last_message = ""
        elif isinstance(messages[-1], dict):
            last_message = messages[-1].get("content", "")
        else:
            last_message = messages[-1].content if hasattr(messages[-1], 'content') else ""
        
        # 根据不同的prompt类型返回模拟响应
        if "学习画像" in last_message or "profile" in last_message.lower():
            return type('obj', (object,), {'content': '''{
                "knowledge_base": "入门",
                "learning_goal": "期末考试",
                "cognitive_style": "阅读型",
                "weak_points": "TCP/IP协议",
                "learning_habit": "集中式",
                "preferred_format": "文档+题库",
                "learning_progress": "20%",
                "interest_direction": "工程应用"
            }'''})
        
        elif "思维导图" in last_message or "mindmap" in last_message.lower():
            return type('obj', (object,), {'content': '''{
                "title": "计算机网络基础",
                "children": [
                    {"title": "物理层", "children": [{"title": "传输介质"}, {"title": "编码方式"}]},
                    {"title": "数据链路层", "children": [{"title": "MAC地址"}, {"title": "以太网"}]},
                    {"title": "网络层", "children": [{"title": "IP地址"}, {"title": "路由协议"}]},
                    {"title": "传输层", "children": [{"title": "TCP"}, {"title": "UDP"}]}
                ]
            }'''})
        
        elif "选择题" in last_message or "quiz" in last_message.lower():
            return type('obj', (object,), {'content': '''[
                {"question": "TCP协议工作在OSI模型的哪一层？", "options": ["A. 网络层", "B. 传输层", "C. 应用层", "D. 数据链路层"], "answer": "B", "explanation": "TCP是传输层协议，负责端到端的可靠数据传输"},
                {"question": "IP地址192.168.1.1属于哪类地址？", "options": ["A. A类", "B. B类", "C. C类", "D. D类"], "answer": "C", "explanation": "192开头的IP地址属于C类私有地址"},
                {"question": "HTTP协议默认使用哪个端口？", "options": ["A. 21", "B. 22", "C. 80", "D. 443"], "answer": "C", "explanation": "HTTP默认端口是80，HTTPS默认端口是443"},
                {"question": "TCP三次握手的目的是什么？", "options": ["A. 加密数据", "B. 建立可靠连接", "C. 压缩数据", "D. 验证用户"], "answer": "B", "explanation": "三次握手确保双方都能发送和接收数据"},
                {"question": "DNS的作用是什么？", "options": ["A. 文件传输", "B. 域名解析", "C. 邮件发送", "D. 远程登录"], "answer": "B", "explanation": "DNS负责将域名转换为IP地址"}
            ]'''})
        
        elif "PPT" in last_message or "幻灯片" in last_message:
            return type('obj', (object,), {'content': '''[
                {"title": "封面", "content": ["计算机网络基础", "TCP/IP协议详解"]},
                {"title": "目录", "content": ["物理层", "数据链路层", "网络层", "传输层"]},
                {"title": "物理层概述", "content": ["传输介质类型", "信号编码方式", "带宽概念"]},
                {"title": "TCP协议", "content": ["三次握手原理", "可靠传输机制", "流量控制"]},
                {"title": "总结", "content": ["OSI七层模型", "TCP/IP四层模型", "关键协议回顾"]}
            ]'''})
        
        elif "视频脚本" in last_message or "video" in last_message.lower():
            return type('obj', (object,), {'content': '''[
                {"time": "0:00-0:30", "scene": "开场", "content": "大家好，欢迎来到计算机网络基础课程", "visual": "网络拓扑图"},
                {"time": "0:30-1:30", "scene": "TCP介绍", "content": "今天我们来学习TCP协议的三次握手", "visual": "握手示意图"},
                {"time": "1:30-2:30", "scene": "原理讲解", "content": "第一次握手：客户端发送SYN包...", "visual": "数据包动画"},
                {"time": "2:30-3:00", "scene": "总结", "content": "三次握手确保可靠连接建立", "visual": "总结图表"}
            ]'''})
        
        elif "学习路径" in last_message or "路径规划" in last_message:
            return type('obj', (object,), {'content': '''[
                {"day": 1, "goal": "掌握物理层基础", "content": "学习传输介质和编码方式", "resources": ["document", "mindmap"], "duration": "1小时", "check": "完成思维导图"},
                {"day": 2, "goal": "理解数据链路层", "content": "学习MAC地址和以太网协议", "resources": ["document", "video"], "duration": "1.5小时", "check": "完成练习题"},
                {"day": 3, "goal": "掌握网络层", "content": "学习IP地址和路由协议", "resources": ["document", "ppt"], "duration": "1.5小时", "check": "完成测验"},
                {"day": 4, "goal": "深入TCP协议", "content": "学习三次握手和可靠传输", "resources": ["document", "video", "code"], "duration": "2小时", "check": "代码实践"},
                {"day": 5, "goal": "UDP协议", "content": "学习UDP特点和应用场景", "resources": ["document", "quiz"], "duration": "1小时", "check": "完成练习题"},
                {"day": 6, "goal": "应用层协议", "content": "学习HTTP、DNS等协议", "resources": ["document", "ppt"], "duration": "1.5小时", "check": "思维导图总结"},
                {"day": 7, "goal": "综合复习", "content": "回顾所有知识点", "resources": ["quiz", "video"], "duration": "2小时", "check": "模拟测试"}
            ]'''})
        
        else:
            # 默认响应
            return type('obj', (object,), {'content': '这是一个模拟响应。在实际使用中，系统会调用真实的大模型来生成个性化的学习资源和解答。\n\n**功能演示**：\n- 支持对话式学习画像构建\n- 多智能体协同生成多模态资源\n- 个性化学习路径规划\n- 智能辅导答疑\n- 学习效果评估'})

class LLMFactory:
    @staticmethod
    def create_llm(provider: str = None, model: str = None, temperature: float = 0.7):
        """创建LLM实例"""
        provider = provider or DEFAULT_LLM
        
        # 如果没有配置API key，使用模拟模式
        if not DEEPSEEK_API_KEY or DEEPSEEK_API_KEY == "your_deepseek_api_key_here":
            print("⚠️  DeepSeek API key未配置，使用模拟模式进行演示")
            return MockLLM()
        
        if provider.lower() == "deepseek":
            return LLMFactory._create_deepseek_llm(model, temperature)
        elif provider.lower() == "spark":
            return LLMFactory._create_spark_llm(model)
        else:
            return LLMFactory._create_deepseek_llm(model, temperature)
    
    @staticmethod
    def _create_deepseek_llm(model: str = None, temperature: float = 0.7):
        """创建DeepSeek LLM实例"""
        model = model or "deepseek-chat"
        
        if not DEEPSEEK_API_KEY or DEEPSEEK_API_KEY == "your_deepseek_api_key_here":
            raise ValueError(
                "DeepSeek API key not configured! Please set DEEPSEEK_API_KEY in .env file.\n"
                "You can obtain an API key from https://platform.deepseek.com/"
            )
        
        return ChatOpenAI(
            model=model,
            api_key=DEEPSEEK_API_KEY,
            base_url=DEEPSEEK_API_URL,
            temperature=temperature
        )
    
    @staticmethod
    def _create_spark_llm(model: str = None):
        """创建讯飞星火LLM实例"""
        try:
            from sparkai.llm.llm import ChatSparkLLM
            
            return ChatSparkLLM(
                spark_api_url=SPARK_API_URL,
                spark_app_id=SPARK_APP_ID,
                spark_api_key=SPARK_API_KEY,
                spark_api_secret=SPARK_API_SECRET,
                streaming=False
            )
        except ImportError:
            # 如果spark-ai-python不可用，回退到DeepSeek
            return LLMFactory._create_deepseek_llm(model)
