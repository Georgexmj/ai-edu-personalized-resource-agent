# 个性化学习路径规划与精准推送
import json
from typing import Dict, List
from langchain_core.messages import ChatMessage

class PathAgent:
    def __init__(self, llm):
        self.llm = llm

    def plan_learning_path(self, profile: Dict, resources: Dict) -> List[Dict]:
        """生成动态个性化学习路径"""
        prompt = f"""
        作为专业的学习规划师，请为以下学生生成7天的个性化学习路径。
        
        学生画像：{json.dumps(profile, ensure_ascii=False)}
        可用资源：{list(resources.keys())}
        
        要求：
        1. 每天学习时长控制在1-2小时
        2. 按照"基础→进阶→实战"的顺序安排
        3. 优先安排薄弱知识点的学习
        4. 结合学生偏好的资源形式
        5. 每天包含学习目标、学习内容、使用资源、预计时长、检验方式
        
        输出严格JSON格式，示例：
        [
            {{
                "day": 1,
                "goal": "掌握TCP三次握手基本原理",
                "content": "学习TCP协议基础和三次握手过程",
                "resources": ["document", "mindmap"],
                "duration": "1小时",
                "check": "完成课后选择题"
            }}
        ]
        """
        
        response = self.llm.invoke([ChatMessage(role="user", content=prompt)])
        try:
            return json.loads(response.content)
        except:
            # 容错默认路径
            return [
                {"day": 1, "goal": "基础概念学习", "content": f"学习{profile.get('weak_points', '网络基础')}基础概念", 
                 "resources": ["document", "mindmap"], "duration": "1小时", "check": "阅读文档并理解思维导图"}
            ]