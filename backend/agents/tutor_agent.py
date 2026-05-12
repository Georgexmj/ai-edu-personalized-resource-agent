# 多模态答疑Agent：基于学生提问和画像，生成文字解答、图解说明和视频讲解脚本
from langchain_core.messages import ChatMessage
from core.rag import RAGRetriever
from core.safety import ContentSafety
from core.llm_factory import LLMFactory
from typing import Dict

class TutorAgent:
    def __init__(self, llm=None, retriever: RAGRetriever = None, safety: ContentSafety = None):
        self.llm = llm or LLMFactory.create_llm()
        self.retriever = retriever or RAGRetriever()
        self.safety = safety or ContentSafety()

    async def answer_question(self, question: str, profile: Dict) -> Dict:
        """多模态答疑：文字+图解+视频讲解"""
        docs = self.retriever.retrieve(question, k=3)
        context = "\n".join([d.page_content for d in docs])
        
        # 1. 文字解答
        text_prompt = f"""
        基于以下知识回答学生问题：{question}
        要求：
        1. 分步骤讲解，逻辑清晰
        2. 适合{profile.get('knowledge_base', '中级')}水平
        3. 禁止编造内容
        
        上下文：{context}
        """
        text_answer = self.llm.invoke([ChatMessage(role="user", content=text_prompt)]).content
        
        # 2. 图解说明（调用文生图API）
        image_prompt = f"生成一张清晰的示意图，解释{question}的原理"
        image_url = self.generate_image(image_prompt)
        
        # 3. 短视频讲解脚本
        video_prompt = f"生成一个60秒的短视频讲解脚本，解释{question}的核心知识点"
        video_script = self.llm.invoke([ChatMessage(role="user", content=video_prompt)]).content
        
        return {
            "text": text_answer,
            "image": image_url,
            "video_script": video_script
        }

    def generate_image(self, prompt: str) -> str:
        """调用文生图API"""
        return "https://example.com/generated_image.png"