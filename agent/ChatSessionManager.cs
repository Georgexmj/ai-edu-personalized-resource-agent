using System;
using System.Collections.Generic;
using System.Text;

namespace A3.agent
{
    /// <summary>Chat Agent 的 Web Session 管理器：用哈希表管理多用户会话</summary>
    public static class ChatSessionManager
    {
        public record ChatSessionState(
            ChatMain ChatMain,
            string StudentId,
            DateTime CreatedAt
        );

        /// <summary>sessionKey -> ChatSessionState</summary>
        private static readonly Dictionary<string, ChatSessionState> _sessions = new();

        /// <summary>启动新聊天会话，返回 sessionKey</summary>
        public static async Task<(string sessionKey, string welcomeMessage)> StartSession(string studentId)
        {
            var chatMain = new ChatMain(studentId);
            await chatMain.preHandleWeb();

            var sessionKey = Guid.NewGuid().ToString("N")[..8];
            _sessions[sessionKey] = new ChatSessionState(chatMain, studentId, DateTime.Now);

            string welcome = "=== A3 学习系统已就绪 ===\n" +
                "你好！我是你的学习助手。我可以帮你：\n" +
                "- 生成思维导图/流程图 (Mermaid)\n" +
                "- 生成算法动画 (Manim)\n" +
                "- 出题 & 批改试卷\n" +
                "- 搜索你的知识库\n\n" +
                "如需构建学生画像，请点击左侧边栏的「学生画像」按钮进入独立页面。\n\n" +
                "请告诉我你想做什么？";

            return (sessionKey, welcome);
        }

        /// <summary>从历史文件恢复会话，返回 sessionKey</summary>
        public static async Task<(string sessionKey, string welcomeMessage)> StartSessionFromHistory(
            string studentId, string historyFileName)
        {
            var chatMain = new ChatMain(studentId);
            await chatMain.preHandleWebFromHistory(historyFileName);

            var sessionKey = Guid.NewGuid().ToString("N")[..8];
            _sessions[sessionKey] = new ChatSessionState(chatMain, studentId, DateTime.Now);

            string welcome = "=== 历史会话已恢复 ===\n" +
                $"从 {historyFileName} 恢复了之前的对话。让我们继续吧！\n" +
                "你可以继续之前的话题，或者开始新的讨论。";

            return (sessionKey, welcome);
        }

        /// <summary>处理用户消息，返回 (Agent回复, 文件路径列表)</summary>
        public static async Task<(string? response, string[]? files)> ProcessMessage(string sessionKey, string message)
        {
            if (!_sessions.TryGetValue(sessionKey, out var state))
                return (null, null);

            return await state.ChatMain.ProcessMessageAsync(message);
        }

        /// <summary>获取会话的 ChatMain 实例（用于 SSE 流式处理）</summary>
        public static (ChatMain? chatMain, string? studentId) GetSessionState(string sessionKey)
        {
            if (!_sessions.TryGetValue(sessionKey, out var state))
                return (null, null);
            return (state.ChatMain, state.StudentId);
        }

        /// <summary>结束会话并保存</summary>
        public static async Task<bool> EndSession(string sessionKey)
        {
            if (!_sessions.TryGetValue(sessionKey, out var state))
                return false;

            await state.ChatMain.backHandle();
            _sessions.Remove(sessionKey);
            return true;
        }

        /// <summary>检查会话是否存在</summary>
        public static bool SessionExists(string sessionKey)
            => _sessions.ContainsKey(sessionKey);

        /// <summary>获取会话创建时间（用于文件过滤）</summary>
        public static DateTime? GetSessionCreatedAt(string sessionKey)
            => _sessions.TryGetValue(sessionKey, out var state) ? state.CreatedAt : null;

        /// <summary>获取活跃会话数量</summary>
        public static int ActiveSessionCount => _sessions.Count;
    }
}
