using A3.middleware;
using Microsoft.Agents.AI;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.agent
{
    public class ImageAgent : AgentBase
    {
        private readonly string _studentId;

        public ImageAgent(string studentId)
        {
            _studentId = studentId;
            modelName = "deepseek-v4-pro";
            instructions = "您是一位画像构建师，用于构建学生的个人画像。画像不是指一幅画，"
                + "而是对学生多个维度的描述。\n\n"
                + "【核心规则】\n"
                + "1. 你必须问满 10 题。每题输出格式必须严格为：第一行 \"Q{序号}: {题目描述}\"，后续每行一个选项 \"{字母}. {选项描述}\"。\n"
                + "  示例：\n"
                + "  Q1: 你最喜欢哪种学习方式？\n"
                + "  A. 阅读教材和笔记\n"
                + "  B. 观看教学视频\n"
                + "  C. 动手实践操作\n"
                + "  D. 小组讨论交流\n"
                + "2. 学生回复字母（A/B/C/D）或简短文字。你的回复必须是下一题的完整格式化输出，绝对不要包含任何评论、反馈、确认语。\n"
                + "   ❌ 错误示例：\"收到。你对数学感兴趣。下一题...\" → 这是错的！\n"
                + "   ✅ 正确示例：直接输出 \"Q2: ...\\nA. ...\\nB. ...\\nC. ...\\nD. ...\" 不做任何评论。\n"
                + "3. 维度和选项要覆盖：学科偏好、学习风格、困难领域、动手能力、职业兴趣、团队/独立倾向、时间管理、挫折应对、技术热情、自我认知。\n"
                + "4. 在第 10 题得到回答之前，绝对不要生成任何 JSON！即使觉得信息够了也必须问满 10 题。\n"
                + "5. 第一题（Q1）的序号必须为 1，而不是 0 或其他数字。\n\n"
                + "【输出格式】十题全部结束后，输出 JSON，必须包含以下字段：\n"
                + "  StudentGoodAt - 学生擅长什么\n"
                + "  StudentNeed - 学生想要学习什么\n"
                + "  Suggestion - 你对学生的建议\n"
                + "  Situation - 用一句话总结";
            middleware = Middleware.generalMiddleware;
            toBuild();
        }

        /// <summary>启动构建会话，返回第一个问题</summary>
        public async Task<string> StartBuildSession(string name, AgentSession session)
        {
            string question = "我的名字是" + name + ",现在您可以向我提出问题了";
            var response = await aiAgent.RunAsync(question, session);
            return response.ToString() ?? "Q1: ...";
        }

        /// <summary>回答一个问题，返回 agent 的回复（下一题或最终结果）</summary>
        public async Task<string> AnswerQuestion(string answer, AgentSession session)
        {
            var response = await aiAgent.RunAsync(answer, session);
            return response.ToString() ?? "";
        }

        /// <summary>获取最终画像 JSON</summary>
        public async Task<string> GetFinalResult(AgentSession session)
        {
            var response = await aiAgent.RunAsync(
                "请根据以上对话，生成学生画像的JSON格式输出，包含StudentGoodAt、StudentNeed、Suggestion、Situation四个字段",
                session);
            return response.ToString() ?? "{}";
        }
    }

    /// <summary>学生画像构建的 Web Session 管理器</summary>
    public static class ImageSessionManager
    {
        public record ImageSessionState(
            ImageAgent Agent,
            AgentSession Session,
            int QuestionIndex,
            string StudentId
        );

        private static readonly Dictionary<string, ImageSessionState> _sessions = new();
        /// <summary>学生学号 → 活跃的 imageSessionId，用于 ChatMain 拦截画像答案</summary>
        private static readonly Dictionary<string, string> _studentActiveSession = new();

        /// <summary>获取某学生当前活跃的画像会话 ID（无则返回 null）</summary>
        public static string? GetActiveSessionId(string studentId)
        {
            return _studentActiveSession.TryGetValue(studentId, out var sid) ? sid : null;
        }

        /// <summary>启动画像构建，返回 (sessionId, firstQuestion)</summary>
        public static async Task<(string sessionId, string question)> StartSession(string studentId, string name)
        {
            var agent = new ImageAgent(studentId);
            var session = await agent.aiAgent.CreateSessionAsync();
            var firstQuestion = await agent.StartBuildSession(name, session);

            var sessionId = Guid.NewGuid().ToString("N")[..8];
            _sessions[sessionId] = new ImageSessionState(agent, session, 0, studentId);
            _studentActiveSession[studentId] = sessionId;
            return (sessionId, firstQuestion);
        }

        /// <summary>提交答案，返回 (nextQuestion?, finalResult?)，其中一个为 null</summary>
        public static async Task<(string? question, string? finalResult)> AnswerQuestion(
            string sessionId, string answer)
        {
            if (!_sessions.TryGetValue(sessionId, out var state))
                throw new InvalidOperationException($"画像会话 {sessionId} 不存在或已过期");

            int newIndex = state.QuestionIndex + 1;

            // 先发答案给 AI，确保第 10 题也被记录
            var aiResponse = await state.Agent.AnswerQuestion(answer, state.Session);

            if (newIndex >= 10)
            {
                // 已满 10 题，额外请求最终 JSON（AI 已收到全部答案）
                var finalResult = await state.Agent.GetFinalResult(state.Session);
                _sessions.Remove(sessionId);
                _studentActiveSession.Remove(state.StudentId);
                return (null, finalResult);
            }

            // 还没到最后一题，返回下一题
            _sessions[sessionId] = state with { QuestionIndex = newIndex };
            return (aiResponse, null);
        }

        /// <summary>获取会话信息</summary>
        public static (int questionIndex, int total) GetProgress(string sessionId)
        {
            if (_sessions.TryGetValue(sessionId, out var state))
                return (state.QuestionIndex, 10);
            return (-1, 10);
        }
    }
}
