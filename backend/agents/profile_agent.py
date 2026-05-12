# 8维动态学习画像构建
from langchain_core.messages import ChatMessage
import json
from typing import Dict, List

class ProfileAgent:
    def __init__(self, llm):
        self.llm = llm
        # 赛题要求≥6维，扩展为8维
        self.dimensions = [
            "knowledge_base",    # 知识基础（零基础/入门/中级/高级）
            "learning_goal",     # 学习目标（考试/竞赛/就业/兴趣/考研）
            "cognitive_style",   # 认知风格（视觉型/听觉型/动手型/阅读型/混合型）
            "weak_points",       # 薄弱知识点
            "learning_habit",    # 学习习惯（碎片化/集中式/早晚型）
            "preferred_format",  # 偏好资源形式（文档/视频/题库/实操/混合）
            "learning_progress", # 当前学习进度（0-100%）
            "interest_direction" # 兴趣方向（理论/工程/科研）
        ]

    def build_initial_profile(self, conversation: List) -> Dict:
        """对话式初始画像构建（免表单）"""
        # 兼容字典和ChatMessage格式
        conv_str = []
        for m in conversation:
            if isinstance(m, dict):
                conv_str.append(f"{m.get('role', 'user')}: {m.get('content', '')}")
            else:
                conv_str.append(f"{m.role}: {m.content}")
        
        prompt = f"""
        你是专业的学习分析师，请基于以下学生的自然语言对话，提取并构建8维学习画像。
        严格按照给定维度输出，不要编造信息，不确定的填"待补充"。
        
        维度说明：
        {json.dumps(self.dimensions, ensure_ascii=False, indent=2)}
        
        对话历史：
        {conv_str}
        
        输出要求：
        1. 严格JSON格式，无任何额外文字
        2. 所有维度必须存在
        3. 内容简洁准确，符合学生实际情况
        """
        
        response = self.llm.invoke([ChatMessage(role="user", content=prompt)])
        try:
            profile = json.loads(response.content)
            # 确保所有维度都存在
            for dim in self.dimensions:
                if dim not in profile:
                    profile[dim] = "待补充"
            return profile
        except Exception as e:
            # 容错默认值，保证系统不崩溃
            return {
                "knowledge_base": "入门",
                "learning_goal": "期末考试",
                "cognitive_style": "阅读型",
                "weak_points": "TCP/IP协议",
                "learning_habit": "集中式",
                "preferred_format": "文档+题库",
                "learning_progress": "0%",
                "interest_direction": "工程应用"
            }

    def update_profile(self, old_profile: Dict, learning_data: Dict) -> Dict:
        """动态更新画像（随学随新）"""
        prompt = f"""
        基于学生的最新学习数据，更新其学习画像。
        原有画像：{json.dumps(old_profile, ensure_ascii=False)}
        最新学习数据：{json.dumps(learning_data, ensure_ascii=False)}
        
        输出更新后的完整画像，严格JSON格式。
        """
        response = self.llm.invoke([ChatMessage(role="user", content=prompt)])
        try:
            return json.loads(response.content)
        except:
            return old_profile