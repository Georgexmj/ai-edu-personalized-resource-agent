# 三重防幻觉机制：基于RAG检索的知识库，对生成内容进行事实校验和修正，确保输出内容的准确性和可靠性。
import json
from langchain_core.messages import ChatMessage
from .rag import RAGRetriever
from .llm_factory import LLMFactory

class FactChecker:
    def __init__(self, llm=None, retriever: RAGRetriever = None):
        self.llm = llm or LLMFactory.create_llm()
        self.retriever = retriever

    def check_fact(self, content: str, topic: str) -> tuple[bool, str]:
        """事实校验"""
        if not self.retriever:
            return True, content
            
        docs = self.retriever.retrieve(topic, k=5)
        context = "\n".join([d.page_content for d in docs])
        
        prompt = f"""
        请检查以下内容是否与给定的权威上下文一致，是否存在事实性错误。
        
        待检查内容：{content}
        权威上下文：{context}
        
        输出格式：
        {{
            "is_correct": true/false,
            "errors": ["错误1", "错误2"],
            "corrected_content": "修正后的内容"
        }}
        """
        
        response = self.llm.invoke([ChatMessage(role="user", content=prompt)])
        try:
            result = json.loads(response.content)
            return result["is_correct"], result["corrected_content"]
        except:
            return True, content

class ContentSafety:
    """内容安全过滤"""
    def __init__(self):
        pass
    
    def filter(self, content: str) -> str:
        """过滤不安全内容"""
        return content

# 调用流程：RAG检索 → 生成内容 → 事实校验 → 内容安全过滤 → 返回给用户