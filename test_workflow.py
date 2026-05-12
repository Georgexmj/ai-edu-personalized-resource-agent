#!/usr/bin/env python3
from agents.manager_agent import ManagerAgent
from core.rag import RAGRetriever
from core.safety import ContentSafety
from models.state import AgentState
import asyncio

async def test_workflow():
    rag = RAGRetriever()
    safety = ContentSafety()
    manager = ManagerAgent(rag, safety)
    
    state = AgentState(
        user_id='test123',
        conversation=[{'role': 'user', 'content': '帮我构建学习画像'}],
        student_profile={},
        generated_resources={},
        learning_path=[],
        learning_evaluation={}
    )
    
    async for event in manager.run_workflow(state):
        print(f'Event type: {event.get("type")}')

asyncio.run(test_workflow())
print('Test completed!')
