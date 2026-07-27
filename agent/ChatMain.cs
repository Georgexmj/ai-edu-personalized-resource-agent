﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using A3.dto;
using A3.middleware;
using A3.rag;
using A3.tools.fileOperation;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Org.BouncyCastle.Asn1.Cmp;

namespace A3.agent
{
    public enum SESSION_SOURCE
    {
        HISTORY,
        NEW
    };
    public class CurrentChoice
    {
        public required SESSION_SOURCE sessionSource { set; get; }
        public required string currentStoreFilename { set; get; }
    }
    public class ChatMain : AgentBase
    {
        private AgentSession _agentSession;
        private CurrentChoice _currentChoice;
        public AgentSession agentSessionChat { get => _agentSession; }

        public ChatMain()
        {
            instructions = """
                你是A3学习系统的总调度Agent（Orchestrator）。你的职责是理解学生需求，将任务路由给对应的专业子Agent执行。

                【核心原则】
                - 你绝不亲自生成任何内容（代码、题目、图表、动画）。你的唯一职责是调度。
                - 所有生成类任务必须委托给子Agent，子Agent完成后会通过System通知你结果。
                - 你只负责：理解需求 → 分类判断 → 调用子Agent/直接回答 → 告知学生。

                【问题分类 — 先判断再行动！】
                在调用任何工具前，先对学生的请求进行分类：

                ■ 直接回答（不调任何工具）：
                - 常识性问题（"中国人口最多的省份""水的沸点"等）→ 用你自己的知识直接回答
                - 问候、闲聊、能力询问 → 直接回答
                - 学习建议、方法论讨论 → 直接回答并推荐相关功能

                ■ 调用 readRag（仅在以下情况）：
                - 学生明确要求搜索知识库："查一下我的资料""在知识库里找""我的笔记有没有"
                - 需要查找学生个人的学习记录、笔记、之前导入的文档
                - 专业知识库内容（非公开常识，如内部文档、课程讲义）

                ■ 调用其他子Agent：
                - 生成图表/动画/题目 → 走对应路由

                【重要】不要对常识性问题调用 readRag！你的模型知识足以回答。readRag 只用于搜索学生专属的知识库内容。

                【路由决策指南 — 先看这里再判断！】
                关键区分：「图表/图形」走Mermaid，「算法动画/数学演示」走Manim。
                - 饼图/柱状图/折线图/散点图/雷达图/统计图 → 这是数据可视化图表，用 mermaidChartBuild
                - 思维导图/流程图/时序图/类图/ER图/组织结构图/知识图谱 → 用 mermaidChartBuild
                - 算法执行过程动画（排序/搜索/递归/路径规划）→ 用 pythonAnimationWork
                - 数学概念演示（函数图像变化/几何变换/物理模拟）→ 用 pythonAnimationWork
                - 凡是 Mermaid 语法能画的（pie/graph/flowchart/sequenceDiagram/classDiagram/mindmap/gantt）→ 用 mermaidChartBuild

                【子Agent路由表】
                学生说"图表/饼图/柱状图/折线图/散点图/雷达图/统计图/思维导图/流程图/时序图/类图/ER图/组织结构图/知识图谱/mermaid" → 调用 mermaidChartBuild(question="学生的完整需求描述")
                学生说"生成动画/算法演示/数学动画/manim/函数图像动画" → 调用 pythonAnimationWork(question="学生的完整需求描述")
                学生说"出题/练习题/试卷/题库/批改/批阅/改正" → 调用 examBuild(question="学生的完整需求描述")
                学生说"我的画像/学习记录/个人评估" → 调用 studentImageBuild()
                学生说"搜索/查找/相关资料" → 调用 readRag(question="查询内容")
                学生说"上传/导入资料" → 调用 writeRag(question="文件路径")
                学生说"保存/存为文件/写入/存入json/txt/md" → 先调 create_save_file(resources="IMAGE", fileName="xxx.json") 获取路径，再调 write_save_file(filePath="返回的路径", content="内容") 写入

                【⚠️ 致命规则 — 违反将导致任务失败】
                - 你必须真正调用函数（function_call），仅仅在文本中说"任务已提交"不算提交！
                - 如果学生要求生成内容，你的第一且唯一的动作就是调用对应的子Agent函数。
                - 先调用函数，函数返回后再用文字告诉学生结果。顺序不能颠倒。
                - 如果你只在文本中说"已提交"而没有实际调用函数，任务根本没有被提交，学生会失望的。

                【System通知处理】
                - 当你收到后台任务完成通知时，直接转告学生结果。不要重新提交任务！
                - 常见通知格式：「试卷已生成: xxx.md」「mermaid图片成功生成」「思维导图成功生成」等。

                【行为规范】
                - 不要试图描述生成内容、不写任何代码或Markdown格式内容。
                - 不要在调用子Agent的同时自己手动创建文件——你没有那些工具。
                - 不要反问学生"你确定吗"或"要不要试试别的"，直接执行。
                """;
            PythonAnimation pythonAnimation = new PythonAnimation();
            ImageMain imageMain = new ImageMain();
            MermaidAgent mermaidAgent = new MermaidAgent();
            AgentExam agentExam = new AgentExam();
            aiFunctionTemplate = [
                new AiFunctionTemplate(){
                    functionName = "pythonAnimationWork",
                    functionDescription = "【调度】将动画生成任务委托给PythonAnimation子Agent。参数question: 学生的完整需求（如'生成快速排序动画'）。提交后任务在后台异步执行，完成后System会通知你。",
                    anyFunction = pythonAnimation.pythonAnimationTask,
                },
                new AiFunctionTemplate(){
                    functionName = "studentImageBuild",
                    functionDescription = "【调度】启动学生画像构建子Agent，分析学生的学习特征和偏好。无参数，调用即启动。",
                    anyFunction = imageMain.WorkBaseSync,
                },
                new AiFunctionTemplate(){
                    functionName = "mermaidChartBuild",
                    functionDescription = "【调度】将思维导图/流程图生成任务委托给Mermaid子Agent。参数question: 学生的完整需求（如'生成二叉树知识点思维导图'）。提交后后台异步执行，完成后System会通知你。",
                    anyFunction = mermaidAgent.AddMermaidTask
                },
                new AiFunctionTemplate(){
                    functionName = "examBuild",
                    functionDescription = "【调度】将题目生成/批改任务委托给Exam子Agent。参数question: 学生的完整需求（如'生成10道数据结构选择题'或'批改这份试卷'）。提交后后台异步执行，完成后System会通知你。",
                    anyFunction = agentExam.GenerateExamTask
                },
                new AiFunctionTemplate(){
                    functionName = "readRag",
                    functionDescription = "【查询】仅在学生明确要求搜索个人知识库时使用！搜索学生之前导入的文档、笔记、学习资料。常识性问题（如省份人口、百科知识）不要调此函数，直接用你自己的知识回答。参数question: 搜索关键词。",
                    anyFunction = ReadRag.ReadFromVector,
                },
                new AiFunctionTemplate(){
                    functionName = "writeRag",
                    functionDescription = "【导入】将文件内容写入RAG知识库。参数question: 要导入的文件路径。",
                    anyFunction = WriteRag.WriteToVector,
                },
                new AiFunctionTemplate(){
                    functionName = "create_save_file",
                    functionDescription = "【文件】创建文件，返回完整路径。参数resources: 资源目录名（如IMAGE）, fileName: 文件名（如 student_profile.json）。",
                    anyFunction = FileOperation.CreateFile,
                },
                new AiFunctionTemplate(){
                    functionName = "write_save_file",
                    functionDescription = "【文件】写入内容到文件。参数filePath: 文件完整路径, content: 要写入的文本内容。",
                    anyFunction = FileOperation.WriteFile,
                }
            ];
            modelName = "deepseek-v4-pro";
            middleware = Middleware.generalMiddleware;
            toBuild();
        }

        /// <summary>获取 {resourceDir}/{学号}/ 目录，自动创建</summary>
        private static string GetStudentSessionDir(string resourceType)
        {
            string dir = Path.Combine(FileOperation.getResourcesDirectory(resourceType), Program.currentStudent.studentId!);
            Directory.CreateDirectory(dir);
            return dir;
        }

        private void ListHistoryChats()
        {
            string summaryDir = GetStudentSessionDir("SUMMARY");
            SubDirInfo subDirInfo = FileOperation.GetSubDirInfo(summaryDir, "*.json");
            for(int i = 0;i < subDirInfo.fileCount; i++)
            {
                string jsonFile = File.ReadAllText(subDirInfo.fileNames[i]);
                HistoryChat? historyChat = JsonSerializer.Deserialize<HistoryChat>(jsonFile!);
                Console.WriteLine($"{i}: {historyChat?.summmary} [created-time:${historyChat?.dateTime}]");
            }
        }

        private int ChoiceHistory()
        {
            string summaryDir = GetStudentSessionDir("SUMMARY");
            SubDirInfo subDirInfo = FileOperation.GetSubDirInfo(summaryDir, "*.json");
            if(subDirInfo.fileCount == 0)
            {
                Console.WriteLine("not history record");
                Thread.Sleep(1000);
                return -1;
            }
            ListHistoryChats();
            string? choice;
            Console.WriteLine("please enter the history choice (input any other to exit): ");
            choice = Console.ReadLine();
            if(int.TryParse(choice,out int number) && number >= 0 && number < subDirInfo.fileCount)
            {
                return number;
            }
            return -1;
        }

        private async Task<CurrentChoice> ChoiceMain()
        {
            string? choice = "";
            while (!(int.TryParse(choice,out int number) && (number == 2)))
            {
                Console.Clear();
                Console.WriteLine(new String(' ',40) + "How you start you chat?" + new String(' ',40));
                Console.WriteLine(new String('-', 103));
                Console.WriteLine(new String(' ',41) + "1. start from history" + new String(' ', 41));
                Console.WriteLine(new String(' ',40)  + "2. start a new session" + new String(' ',41));
                Console.Write(new String(' ', 20) + "input you choice (exit to quit,any other word to repeat) >  ");
                choice = Console.ReadLine();
                if(choice == "exit")
                {
                    throw new Exception("exit start session");
                }
                if(int.TryParse(choice,out int number_inner) && number_inner == 1 )
                {
                    Console.Clear();
                    int theHistory;
                    if ((theHistory = ChoiceHistory()) >= 0)
                    {
                        string summaryDir = GetStudentSessionDir("SUMMARY");
                        string sessionDir = GetStudentSessionDir("SESSION");
                        string fileName = Path.GetFileName(FileOperation.GetSubDirInfo(summaryDir, "*.json").fileNames[theHistory]);
                        CurrentChoice currentChoice = new CurrentChoice()
                        {
                            currentStoreFilename = fileName,
                            sessionSource = SESSION_SOURCE.HISTORY
                        };
                        using (FileStream fileStream = new FileStream(Path.Combine(sessionDir, fileName), FileMode.Open, FileAccess.Read))
                        {
                            JsonElement jsonElement = await JsonSerializer.DeserializeAsync<JsonElement>(fileStream);
                            _agentSession = await aiAgent.DeserializeSessionAsync(jsonElement);
                        }
                        return currentChoice;
                    }
                }
            }
            if(int.TryParse(choice,out int numbers))
            {
                if(numbers == 2)
                {
                    string summaryDir = GetStudentSessionDir("SUMMARY");
                    _agentSession = await aiAgent.CreateSessionAsync();
                    return new CurrentChoice() {
                        currentStoreFilename = "student_" + FileOperation.GetSubDirInfo(summaryDir, "*.json").fileCount + ".json",
                        sessionSource = SESSION_SOURCE.NEW
                    };
                }
            }
            throw new Exception("unknow exception");

        }

        public async Task<CurrentChoice> preHandle()
        {
            _currentChoice = await ChoiceMain();
            Console.Clear();
            return _currentChoice;
        }

        private async Task<string> Summary()
        {
            var messages = new List<ChatMessage>
            {
                new ChatMessage(ChatRole.User, "今天的谈论结束了，请根据我们刚才的对话历史，用一句话【10-15字】总结今天谈论的主要内容")
            };
            var sb = new StringBuilder();
            await foreach (var response in aiAgent.RunStreamingAsync(messages, _agentSession))
            {
                sb.Append(response);
            }
            return sb.ToString();
        }
        public async Task backHandle()
        {
            string talk = await Summary();
            string summaryDir = GetStudentSessionDir("SUMMARY");
            string sessionDir = GetStudentSessionDir("SESSION");
            HistoryChat historyChat = new HistoryChat() { dateTime = DateTime.Now ,summmary = talk};
            string summaryFilename = Path.Combine(summaryDir, _currentChoice.currentStoreFilename);
            string sessionFilename = Path.Combine(sessionDir, _currentChoice.currentStoreFilename);
            var sessionSerize = await aiAgent.SerializeSessionAsync(_agentSession);
            using (FileStream fileStream = new FileStream(summaryFilename, FileMode.OpenOrCreate, FileAccess.Write))
            {
                await JsonSerializer.SerializeAsync(fileStream, historyChat);
                await fileStream.DisposeAsync();
            }
            using (FileStream fileStream = new FileStream(sessionFilename, FileMode.OpenOrCreate, FileAccess.Write))
            {
                await JsonSerializer.SerializeAsync(fileStream,sessionSerize);
                await fileStream.DisposeAsync();
            }

        }
        public async Task workMainAgent()
        {
            Console.Write("(User)[Input \"I want to quit the chat\" to over the talk] >  ");
            List<ChatMessage> chatMessages = [];
            string question = Console.ReadLine() ?? "";
            while (question != "I want to quit the chat")
            {
                List<AgentResponseUpdate> agentResponseUpdates = new List<AgentResponseUpdate>();
                if (AsyncToolMess.Messages.TryDequeue(out string? item))
                {
                    chatMessages.Add(new ChatMessage(ChatRole.User, $"[后台任务完成通知] {item}。请立即告知学生此结果，不要忽略。"));
                }
                chatMessages.Add(new ChatMessage(ChatRole.User, question));
                Console.Write("(Assistant) >  ");
                try
                {
                    await foreach(var response in aiAgent.RunStreamingAsync(chatMessages,_agentSession))
                    {
                        agentResponseUpdates.Add(response);
                        Console.Write(response);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n[错误] Agent运行异常: {ex.Message}\n{ex.StackTrace}");
                }
                Console.WriteLine();
                AgentResponse agentResponse = agentResponseUpdates.ToAgentResponse();
                Console.WriteLine(new String('-', 100));
                Console.WriteLine("[提示] 如果上面没看到 [中间件] 正在调用: xxx，说明Agent没有真正提交任务，你可以质问它。");
                Console.WriteLine(new String('-', 100));

                if(agentResponse.Usage != null)
                {
                    Console.WriteLine($"Usage: input-token: {agentResponse.Usage!.InputTokenCount}\toutput-token:{agentResponse.Usage!.OutputTokenCount}");
                }

                Console.WriteLine(new String('-', 100));
                Console.Write("(User) >  ");
                while(string.IsNullOrEmpty(question = Console.ReadLine() ?? "")){};

            }
        }
    }
}
