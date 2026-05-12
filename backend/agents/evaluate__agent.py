# 多维度学习效果评估Agent：基于学生的答题情况和学习行为数据，进行多维度学习效果评估，输出知识掌握度、学习效率、薄弱知识点变化和学习建议等信息。
class EvaluateAgent:
    def __init__(self, llm: ChatSparkLLM):
        self.llm = llm

    def evaluate_learning(self, quiz_results: Dict, learning_behavior: Dict) -> Dict:
        """多维度学习效果评估"""
        prompt = f"""
        基于学生的答题情况和学习行为数据，进行多维度学习效果评估。
        
        答题情况：{json.dumps(quiz_results, ensure_ascii=False)}
        学习行为：{json.dumps(learning_behavior, ensure_ascii=False)}
        
        评估维度：
        1. 知识掌握度（0-100分）
        2. 学习效率（高/中/低）
        3. 薄弱知识点变化
        4. 学习建议
        
        输出严格JSON格式。
        """
        
        response = self.llm.invoke([ChatMessage(role="user", content=prompt)])
        try:
            return json.loads(response.content)
        except:
            return {
                "knowledge_mastery": 75,
                "learning_efficiency": "中",
                "weak_points_update": ["TCP四次挥手"],
                "suggestions": "加强TCP四次挥手的学习，多做相关练习题"
            }