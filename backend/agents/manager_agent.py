#调度和管理智能体的核心模块，负责整体工作流的设计和执行，协调各个智能体的协作，确保系统高效运行并输出最终结果。
from langgraph.graph import StateGraph, END
from typing import AsyncGenerator, Dict, Any
from config import *
from models.state import AgentState
from .profile_agent import ProfileAgent
from .path_agent import PathAgent
from .tutor_agent import TutorAgent
from .evaluate_agent import EvaluateAgent
from .resource_agents import (
    DocumentAgent, MindMapAgent, QuizAgent, PPTAgent, CodeAgent, VideoAgent
)
from core.rag import RAGRetriever
from core.safety import ContentSafety
from core.llm_factory import LLMFactory

class ManagerAgent:
    def __init__(self, retriever: RAGRetriever, safety: ContentSafety):
        self.retriever = retriever
        self.safety = safety
        
        # 初始化大模型（使用LLM工厂）
        self.llm = LLMFactory.create_llm()
        
        # 初始化所有智能体
        self.profile_agent = ProfileAgent(self.llm)
        self.path_agent = PathAgent(self.llm)
        self.tutor_agent = TutorAgent(self.llm, self.retriever, self.safety)
        self.evaluate_agent = EvaluateAgent(self.llm)
        
        # 资源生成智能体群
        self.resource_agents = {
            "document": DocumentAgent(self.llm, self.retriever, self.safety),
            "mindmap": MindMapAgent(self.llm, self.retriever, self.safety),
            "quiz": QuizAgent(self.llm, self.retriever, self.safety),
            "ppt": PPTAgent(self.llm, self.retriever, self.safety),
            "code": CodeAgent(self.llm, self.retriever, self.safety),
            "video": VideoAgent(self.llm, self.retriever, self.safety)
        }
        
        # 构建工作流
        self.workflow = self._build_workflow()
        self.final_state = None

    def _build_workflow(self) -> StateGraph:
        workflow = StateGraph(AgentState)
        
        workflow.add_node("build_profile", self._build_profile_node)
        workflow.add_node("generate_resources", self._generate_resources_node)
        workflow.add_node("plan_path", self._plan_path_node)
        
        workflow.set_entry_point("build_profile")
        workflow.add_edge("build_profile", "generate_resources")
        workflow.add_edge("generate_resources", "plan_path")
        workflow.add_edge("plan_path", END)
        
        return workflow.compile()

    async def _build_profile_node(self, state: AgentState) -> AgentState:
        profile = self.profile_agent.build_initial_profile(state.conversation)
        state.student_profile = profile
        return state

    async def _generate_resources_node(self, state: AgentState) -> AgentState:
        weak_points = state.student_profile["weak_points"]
        resources = {}

        for name, agent in self.resource_agents.items():
            resource = await agent.generate(weak_points, state.student_profile)
            resources[name] = resource

        state.generated_resources = resources
        return state

    async def _plan_path_node(self, state: AgentState) -> AgentState:
        path = self.path_agent.plan_learning_path(
            state.student_profile, state.generated_resources
        )
        state.learning_path = path
        return state

    async def run_workflow(self, initial_state: AgentState) -> AsyncGenerator[Dict, None]:
        final_values = {}
        async for event in self.workflow.astream(initial_state, stream_mode="values"):
            # 处理LangGraph事件
            if isinstance(event, dict):
                # 直接获取值或从"values"键获取
                values = event.get("values", event)
                final_values.update(values)
                
                # 检查并输出学习画像
                if "student_profile" in values and values["student_profile"]:
                    yield {"type": "profile", "content": values["student_profile"]}
                
                # 检查并输出生成的资源
                if "generated_resources" in values and values["generated_resources"]:
                    yield {"type": "resources", "content": values["generated_resources"]}
                
                # 检查并输出学习路径
                if "learning_path" in values and values["learning_path"]:
                    yield {"type": "path", "content": values["learning_path"]}
        
        self.final_state = final_values

    def get_final_state(self) -> AgentState:
        return self.final_state
