using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace A3.agent
{
    public class ImageMain : AgentBase
    {
        private readonly string _studentId;

        public ImageMain(string studentId)
        {
            _studentId = studentId;
        }

        /// <summary>Chat 中触发画像构建时，通过 ImageSessionManager 启动会话，返回 sessionId 和首题</summary>
        public override async Task<string> WorkBaseSync()
        {
            var (sessionId, firstQuestion) = await ImageSessionManager.StartSession(_studentId, "学生");
            var result = new
            {
                Status = "Started",
                ImageSessionId = sessionId,
                FirstQuestion = firstQuestion,
                Message = "学生画像构建已启动。请使用 [IMAGE_SESSION:" + sessionId + "] 继续回答10道选择题完成画像。"
            };
            return JsonSerializer.Serialize(result);
        }
    }
}
