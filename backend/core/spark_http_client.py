"""
讯飞星火 HTTP 客户端
替代原来的 WebSocket 方式，使用简单的 Bearer Token 鉴权
"""
import requests
import json
from typing import List, Dict, Any, Generator, Optional


class SparkHttpClient:
    """讯飞星火大模型 HTTP 客户端"""
    
    def __init__(self, api_key: str, api_url: str, model: str = "generalv2"):
        self.api_key = api_key
        self.api_url = api_url
        self.model = model
        self.temperature = 0.5
        self.max_tokens = 2000

    def chat(self, messages: List[Dict], stream: bool = False, **kwargs) -> Any:
        """
        发送聊天请求
        
        Args:
            messages: 消息列表，格式 [{"role": "user", "content": "..."}]
            stream: 是否流式输出
            **kwargs: 可选参数 temperature, max_tokens
            
        Returns:
            非流式返回字符串内容，流式返回生成器
        """
        headers = {
            "Authorization": f"Bearer {self.api_key}",
            "Content-Type": "application/json"
        }
        
        data = {
            "model": kwargs.get("model", self.model),
            "messages": messages,
            "stream": stream,
            "temperature": kwargs.get("temperature", self.temperature),
            "max_tokens": kwargs.get("max_tokens", self.max_tokens)
        }
        
        if stream:
            return self._stream_request(headers, data)
        else:
            return self._sync_request(headers, data)
    
    def _sync_request(self, headers: Dict, data: Dict) -> str:
        """同步请求（非流式）"""
        try:
            response = requests.post(self.api_url, headers=headers, json=data, timeout=60)
            response.raise_for_status()
            result = response.json()
            
            # 检查错误
            if "error" in result:
                raise Exception(f"API 错误: {result['error'].get('message', '未知错误')}")
            
            # 提取内容
            if "choices" in result and len(result["choices"]) > 0:
                return result["choices"][0]["message"]["content"]
            else:
                return str(result)
                
        except requests.exceptions.RequestException as e:
            raise Exception(f"HTTP 请求失败: {str(e)}")
    
    def _stream_request(self, headers: Dict, data: Dict) -> Generator:
        """流式请求，返回生成器"""
        try:
            response = requests.post(
                self.api_url, 
                headers=headers, 
                json=data, 
                stream=True,
                timeout=60
            )
            response.raise_for_status()
            
            for line in response.iter_lines():
                if line:
                    line = line.decode('utf-8')
                    if line.startswith("data:"):
                        chunk = line[5:].strip()
                        if chunk and chunk != "[DONE]":
                            try:
                                chunk_json = json.loads(chunk)
                                if "choices" in chunk_json and chunk_json["choices"]:
                                    delta = chunk_json["choices"][0].get("delta", {})
                                    content = delta.get("content", "")
                                    if content:
                                        yield content
                            except json.JSONDecodeError:
                                pass
        except requests.exceptions.RequestException as e:
            raise Exception(f"流式请求失败: {str(e)}")
    
    def invoke(self, messages: List[Any]) -> Any:
        """
        兼容原 ChatSparkLLM 的 invoke 方法
        接收 ChatMessage 对象列表，返回包含 content 的响应对象
        """
        # 转换消息格式
        formatted_messages = []
        for msg in messages:
            if hasattr(msg, 'role') and hasattr(msg, 'content'):
                formatted_messages.append({
                    "role": msg.role,
                    "content": msg.content
                })
            elif isinstance(msg, dict):
                formatted_messages.append(msg)
            else:
                formatted_messages.append({
                    "role": "user",
                    "content": str(msg)
                })
        
        content = self.chat(formatted_messages, stream=False)
        
        # 返回一个类响应对象
        class Response:
            def __init__(self, content):
                self.content = content
        
        return Response(content)
    
    async def ainvoke(self, messages: List[Any]) -> Any:
        """异步调用（同步实现，可后续优化）"""
        return self.invoke(messages)