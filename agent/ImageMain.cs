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
        public override async Task<string> WorkBaseSync()
        {
            ImageAgent imageAgent = new ImageAgent();
            var result = await imageAgent.ImageAgentBuild();
            var studentImage = new
            {
                Status = "Success",
                Message = "学生画像构建完成",
                StudentProfile = result ?? "{}"
            };
            return JsonSerializer.Serialize(studentImage);
        }
    }
}
