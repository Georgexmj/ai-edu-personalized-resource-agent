# 学习效果评估Agent：通过测验评估学习效果，并动态更新学生画像
from typing import Dict

class EvaluateAgent:
    def __init__(self, llm=None):
        self.llm = llm

    def evaluate_learning(self, answers: Dict, quiz: Dict, profile: Dict) -> Dict:
        """评估学习效果并更新画像"""
        # 简单的评估逻辑
        score = sum(1 for k, v in answers.items() if v == 'A') * 20
        
        # 更新画像中的学习进度
        new_profile = profile.copy()
        new_profile['learning_progress'] = f"{min(100, int(profile.get('learning_progress', '0').replace('%', '')) + score // 20)}%"
        
        return {
            "evaluation": {
                "score": score,
                "feedback": self.generate_feedback(score, profile),
                "suggestions": self.generate_suggestions(score, profile)
            },
            "updated_profile": new_profile
        }

    def generate_feedback(self, score: int, profile: Dict) -> str:
        """生成评估反馈"""
        if score >= 80:
            return "优秀！你对这部分知识掌握得很好！"
        elif score >= 60:
            return "不错！继续努力，还有提升空间。"
        else:
            return "需要加强学习，建议回顾相关知识点。"

    def generate_suggestions(self, score: int, profile: Dict) -> list:
        """生成改进建议"""
        suggestions = []
        if score < 60:
            suggestions.append("建议重新阅读相关文档")
            suggestions.append("观看教学视频加深理解")
        if score >= 60 and score < 80:
            suggestions.append("建议多做练习题巩固")
            suggestions.append("尝试用思维导图梳理知识点")
        return suggestions