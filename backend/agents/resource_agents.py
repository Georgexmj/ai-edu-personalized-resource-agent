# 多智能体协同生成7类多模态资源（文档、思维导图、题库、ppt等）
from abc import ABC, abstractmethod
from langchain_core.messages import ChatMessage
from core.rag import RAGRetriever
from core.safety import ContentSafety
from typing import Dict, List

class BaseResourceAgent(ABC):
    def __init__(self, llm, retriever: RAGRetriever, safety: ContentSafety):
        self.llm = llm
        self.retriever = retriever
        self.safety = safety

    @abstractmethod
    async def generate(self, topic: str, profile: Dict) -> Dict:
        pass

# 文档生成Agent
class DocumentAgent(BaseResourceAgent):
    name = "文档"
    
    async def generate(self, topic: str, profile: Dict) -> Dict:
        docs = self.retriever.retrieve(topic, k=5)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        基于以下权威知识，生成适合{profile.get('knowledge_base', '中级')}水平学生的{topic}知识点讲解文档。
        要求：
        1. 结构清晰，分章节讲解
        2. 语言通俗易懂，避免过于专业的术语
        3. 结合{profile.get('cognitive_style', '阅读型')}认知风格
        4. 重点突出{profile.get('weak_points', '')}相关内容
        5. 所有内容必须基于以下上下文，禁止编造
        
        上下文：
        {context}
        """
        
        content = self.llm.invoke([ChatMessage(role="user", content=prompt)]).content
        
        return {
            "type": "document",
            "title": f"{topic}知识点讲解",
            "content": content,
            "source": [d.metadata.get("source", "课程知识库") for d in docs]
        }

# 思维导图生成Agent
class MindMapAgent(BaseResourceAgent):
    name = "思维导图"
    
    async def generate(self, topic: str, profile: Dict) -> Dict:
        docs = self.retriever.retrieve(topic, k=3)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        基于以下知识，生成{topic}的思维导图结构。
        要求：
        1. 输出JSON格式，包含节点和子节点
        2. 层级清晰，不超过4层
        3. 适合{profile.get('knowledge_base', '中级')}水平
        
        知识内容：
        {context}
        
        输出格式：
        {{
            "title": "中心主题",
            "children": [
                {{"title": "分支1", "children": [{{"title": "子节点"}}]}},
                {{"title": "分支2", "children": []}}
            ]
        }}
        """
        
        content = self.llm.invoke([ChatMessage(role="user", content=prompt)]).content
        
        try:
            import json
            return {"type": "mindmap", "title": f"{topic}思维导图", "content": json.loads(content)}
        except:
            return {
                "type": "mindmap", 
                "title": f"{topic}思维导图", 
                "content": {"title": topic, "children": [{"title": "核心概念", "children": []}]}
            }

# 题库生成Agent
class QuizAgent(BaseResourceAgent):
    name = "题库"
    
    async def generate(self, topic: str, profile: Dict) -> Dict:
        docs = self.retriever.retrieve(topic, k=3)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        基于以下知识，生成5道选择题。
        要求：
        1. 输出JSON格式
        2. 包含题目、选项、正确答案、解析
        3. 难度适合{profile.get('knowledge_base', '中级')}水平
        
        知识内容：
        {context}
        
        输出格式：
        [
            {{
                "question": "题目内容",
                "options": ["A. 选项1", "B. 选项2", "C. 选项3", "D. 选项4"],
                "answer": "A",
                "explanation": "解析说明"
            }}
        ]
        """
        
        content = self.llm.invoke([ChatMessage(role="user", content=prompt)]).content
        
        try:
            import json
            return {"type": "quiz", "title": f"{topic}练习题", "content": json.loads(content)}
        except:
            return {
                "type": "quiz", 
                "title": f"{topic}练习题", 
                "content": [{"question": f"{topic}相关问题", "options": ["A. 选项1", "B. 选项2"], "answer": "A", "explanation": "解析"}]
            }

# PPT大纲生成Agent
class PPTAgent(BaseResourceAgent):
    name = "PPT"
    
    async def generate(self, topic: str, profile: Dict) -> Dict:
        docs = self.retriever.retrieve(topic, k=3)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        基于以下知识，生成{topic}的PPT大纲。
        要求：
        1. 输出JSON格式，包含幻灯片标题和内容要点
        2. 约10-15页
        3. 适合教学演示
        
        知识内容：
        {context}
        
        输出格式：
        [
            {{"title": "封面", "content": ["标题", "副标题"]}},
            {{"title": "目录", "content": ["要点1", "要点2"]}},
            {{"title": "章节1", "content": ["内容1", "内容2"]}}
        ]
        """
        
        content = self.llm.invoke([ChatMessage(role="user", content=prompt)]).content
        
        try:
            import json
            return {"type": "ppt", "title": f"{topic}教学PPT", "content": json.loads(content)}
        except:
            return {
                "type": "ppt", 
                "title": f"{topic}教学PPT", 
                "content": [{"title": "封面", "content": [topic]}, {"title": "内容", "content": ["要点"]}]
            }

# 代码示例Agent
class CodeAgent(BaseResourceAgent):
    name = "代码"
    
    async def generate(self, topic: str, profile: Dict) -> Dict:
        docs = self.retriever.retrieve(topic, k=3)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        基于以下知识，生成相关的Python代码示例。
        要求：
        1. 代码完整可运行
        2. 包含注释说明
        3. 适合{profile.get('knowledge_base', '中级')}水平
        
        知识内容：
        {context}
        """
        
        content = self.llm.invoke([ChatMessage(role="user", content=prompt)]).content
        
        return {"type": "code", "title": f"{topic}代码示例", "content": content}

# 视频脚本Agent
class VideoAgent(BaseResourceAgent):
    name = "视频脚本"
    
    async def generate(self, topic: str, profile: Dict) -> Dict:
        docs = self.retriever.retrieve(topic, k=3)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        基于以下知识，生成一个3分钟的短视频讲解脚本。
        要求：
        1. 输出JSON格式，包含时间轴和内容
        2. 语言口语化，适合视频讲解
        3. 包含画面描述和旁白文字
        4. 适合{profile.get('knowledge_base', '中级')}水平
        
        知识内容：
        {context}
        
        输出格式：
        [
            {{"time": "0:00-0:30", "scene": "开场", "content": "旁白内容", "visual": "画面描述"}},
            {{"time": "0:30-1:30", "scene": "讲解", "content": "旁白内容", "visual": "画面描述"}}
        ]
        """
        
        content = self.llm.invoke([ChatMessage(role="user", content=prompt)]).content
        
        try:
            import json
            return {"type": "video", "title": f"{topic}视频脚本", "content": json.loads(content)}
        except:
            return {
                "type": "video", 
                "title": f"{topic}视频脚本", 
                "content": [{"time": "0:00-1:00", "scene": "开场", "content": f"今天我们来学习{topic}", "visual": "相关图片"}]
            }