# backend/core/rag.py
from langchain_community.vectorstores import Chroma
from langchain_community.embeddings import FakeEmbeddings
from config import CHROMA_PERSIST_DIRECTORY

class RAGRetriever:
    def __init__(self):
        # 使用轻量级的模拟嵌入函数（避免依赖sentence-transformers）
        # 在实际生产环境中，建议使用SentenceTransformerEmbeddings
        self.embedding_function = FakeEmbeddings(size=384)
        self.db = Chroma(
            persist_directory=CHROMA_PERSIST_DIRECTORY,
            collection_name="computer_network_kb",
            embedding_function=self.embedding_function
        )
        self.retriever = self.db.as_retriever(search_kwargs={"k": 3})

    def retrieve(self, query: str, k: int = 3):
        try:
            return self.retriever.get_relevant_documents(query)[:k]
        except Exception as e:
            print(f"RAG检索失败: {e}")
            return []