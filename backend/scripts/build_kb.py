# 构建计网知识库及向量数据库
import os
import sys
sys.path.append(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from langchain_community.document_loaders import DirectoryLoader, TextLoader
from langchain_text_splitters import RecursiveCharacterTextSplitter
from langchain_community.vectorstores import Chroma
from dotenv import load_dotenv

load_dotenv(dotenv_path=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), ".env"))

from config import (
    CHROMA_PERSIST_DIRECTORY,
    KNOWLEDGE_BASE_PATH
)

def build_vector_database():
    print("="*50)
    print("开始构建向量数据库...")
    print(f"知识库路径: {KNOWLEDGE_BASE_PATH}")
    print(f"向量库保存路径: {CHROMA_PERSIST_DIRECTORY}")
    print("="*50)

    # 1. 加载所有Markdown知识库文件
    print("\n1. 正在加载知识库文件...")
    loader = DirectoryLoader(
        KNOWLEDGE_BASE_PATH,
        glob="*.md",
        loader_cls=TextLoader,
        loader_kwargs={"encoding": "utf-8"}
    )
    documents = loader.load()
    print(f"✅ 成功加载 {len(documents)} 个知识库文件")
    for doc in documents:
        print(f"   - {os.path.basename(doc.metadata['source'])}")

    # 2. 教材优化分块策略
    print("\n2. 正在进行文本分块...")
    text_splitter = RecursiveCharacterTextSplitter(
        chunk_size=500,
        chunk_overlap=100,
        separators=["\n## ", "\n### ", "\n#### ", "\n\n", "\n", " ", ""],
        keep_separator=True
    )
    chunks = text_splitter.split_documents(documents)
    print(f"✅ 分块完成，共生成 {len(chunks)} 个文本块")

    # 3. 构建向量库并持久化（使用Chroma内置嵌入）
    print("\n3. 正在生成向量并构建数据库...")
    if os.path.exists(CHROMA_PERSIST_DIRECTORY):
        import shutil
        shutil.rmtree(CHROMA_PERSIST_DIRECTORY)
        print("   已删除旧的向量库")

    db = Chroma.from_documents(
        documents=chunks,
        persist_directory=CHROMA_PERSIST_DIRECTORY,
        collection_name="computer_network_kb"
    )
    db.persist()
    print(f"✅ 向量库构建完成！共存储 {len(chunks)} 个向量")

    # 4. 测试检索效果
    print("\n4. 正在测试检索效果...")
    test_query = "TCP三次握手的过程是什么？"
    results = db.similarity_search(test_query, k=2)
    print(f"测试查询: {test_query}")
    print(f"最相关结果片段: {results[0].page_content[:120]}...")

    print("\n" + "="*50)
    print("🎉 向量库构建全部完成！")
    print("="*50)

if __name__ == "__main__":
    build_vector_database()