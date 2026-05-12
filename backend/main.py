from fastapi import FastAPI, WebSocket, WebSocketDisconnect
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import FileResponse
from pydantic import BaseModel
import json
import uuid
from typing import Dict, List

from config import *
from agents.manager_agent import ManagerAgent
from core.rag import RAGRetriever
from core.safety import ContentSafety
from models.state import AgentState

app = FastAPI(title="个性化学习多智能体系统")

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# 初始化核心组件
rag_retriever = RAGRetriever()
content_safety = ContentSafety()
manager_agent = ManagerAgent(rag_retriever, content_safety)

# 活跃会话存储
active_sessions: Dict[str, Dict] = {}

class QuestionRequest(BaseModel):
    session_id: str
    question: str

class QuizSubmitRequest(BaseModel):
    session_id: str
    answers: Dict[str, str]

@app.get("/api/health")
async def health_check():
    return {"status": "healthy"}

@app.websocket("/ws")
async def websocket_endpoint(websocket: WebSocket):
    await websocket.accept()
    session_id = str(uuid.uuid4())
    active_sessions[session_id] = {
        "conversation": [],
        "state": None
    }
    
    try:
        while True:
            data = await websocket.receive_text()
            message = {"role": "user", "content": data}
            active_sessions[session_id]["conversation"].append(message)
            
            # 运行多智能体工作流
            initial_state = AgentState(
                user_id=session_id,
                conversation=active_sessions[session_id]["conversation"],
                student_profile={},
                generated_resources={},
                learning_path=[],
                learning_evaluation={}
            )
            
            async for event in manager_agent.run_workflow(initial_state):
                await websocket.send_text(json.dumps(event))
            
            active_sessions[session_id]["state"] = manager_agent.get_final_state()
            
    except WebSocketDisconnect:
        if session_id in active_sessions:
            del active_sessions[session_id]

@app.post("/api/tutor")
async def tutor_answer(request: QuestionRequest):
    if request.session_id not in active_sessions:
        return {"error": "会话不存在"}
    
    state = active_sessions[request.session_id]["state"]
    answer = await manager_agent.tutor_agent.answer_question(
        request.question, state.student_profile
    )
    return answer

@app.post("/api/evaluate")
async def evaluate_quiz(request: QuizSubmitRequest):
    if request.session_id not in active_sessions:
        return {"error": "会话不存在"}
    
    state = active_sessions[request.session_id]["state"]
    evaluation = await manager_agent.evaluate_agent.evaluate_learning(
        request.answers, state.generated_resources["quiz"], state.student_profile
    )
    
    # 更新学生画像
    updated_profile = manager_agent.profile_agent.update_profile(
        state.student_profile, {"quiz_results": evaluation}
    )
    active_sessions[request.session_id]["state"].student_profile = updated_profile
    
    return {"evaluation": evaluation, "updated_profile": updated_profile}

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8000)