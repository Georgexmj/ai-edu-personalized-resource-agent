
using A3.middleware;
using Microsoft.Agents.AI;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.agent
{
    public class ImageAgent : AgentBase
    {
        public ImageAgent()
        {
            modelName = "deepseek-v4-pro";
            instructions = "您是一位画像构建师，用于构建学生的个人画像。画像不是指一幅画，"
                + "而是对学生多个维度的描述。\n\n"
                + "【核心规则】\n"
                + "1. 你必须问满 10 题，每题为选择题（A/B/C/D），每题标序号，如 \"Q1: ... A. ... B. ... C. ... D. ...\"\n"
                + "2. 学生只需回复字母（A/B/C/D），也可补充文字。学生回答后，你再出下一题。\n"
                + "3. 维度和选项要覆盖：学科偏好、学习风格、困难领域、动手能力、职业兴趣、团队/独立倾向、时间管理、挫折应对、技术热情、自我认知。\n"
                + "4. 在第十题得到回答之前，绝对不要生成任何 JSON！即使觉得信息够了也必须问满 10 题。\n\n"
                + "【输出格式】十题全部结束后，输出 JSON，必须包含以下字段：\n"
                + "  StudentGoodAt - 学生擅长什么\n"
                + "  StudentNeed - 学生想要学习什么\n"
                + "  Suggestion - 你对学生的建议\n"
                + "  Situation - 用一句话总结";
            middleware = Middleware.generalMiddleware;
            toBuild();
        }
        public async Task<string> ImageAgentBuild(string name="")
        {
            AgentSession session = await aiAgent.CreateSessionAsync();
            if (string.IsNullOrEmpty(name))
            {
                Console.WriteLine("您好，我是画像构建Agent，很高兴为您构建画像，可以告诉我您的姓名嘛: ");
                name = Console.ReadLine() ?? "未知用户";
            }
            var question = "我的名字是" + name + ",现在您可以向我提出问题了";
            for(int i = 0;i < 10; i++)
            {
                var response = await aiAgent.RunAsync(question, session);
                Console.WriteLine($"(Image Assistant): {response.ToString()}");
                Console.Write("(User) >  ");
                var input = Console.ReadLine()?.Trim();
                question = string.IsNullOrWhiteSpace(input) ? "不确定" : input;
            }
            var finalResponse = await aiAgent.RunAsync("请根据以上对话，生成学生画像的JSON格式输出，包含StudentGoodAt、StudentNeed、Suggestion、Situation四个字段", session);
            var result = finalResponse.ToString() ?? "{}";
            Console.WriteLine($"(Image Assistant): 画像构建完成！\n{result}");
            return result;
        }


    }
}
