# 流式生成模块：实现资源生成的流式输出与进度提示，支持边生成边推送给前端，提升用户体验和交互效率。
from fastapi import WebSocket
import json

async def stream_resource_generation(websocket: WebSocket, resource_type: str, generator):
    """流式生成资源并实时推送进度"""
    await websocket.send_text(json.dumps({
        "type": "progress",
        "resource": resource_type,
        "status": "started",
        "percent": 0
    }))
    
    content = ""
    async for chunk in generator.stream():
        content += chunk.content
        percent = min(len(content) / 1000 * 100, 95)  # 简单进度估算
        await websocket.send_text(json.dumps({
            "type": "progress",
            "resource": resource_type,
            "status": "generating",
            "percent": round(percent, 1),
            "chunk": chunk.content
        }))
    
    await websocket.send_text(json.dumps({
        "type": "progress",
        "resource": resource_type,
        "status": "completed",
        "percent": 100,
        "content": content
    }))