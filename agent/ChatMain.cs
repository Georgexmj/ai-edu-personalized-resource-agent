using System;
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
        private readonly string _studentId;
        private AgentSession _agentSession;
        private CurrentChoice _currentChoice;
        public AgentSession agentSessionChat { get => _agentSession; }

        public ChatMain(string studentId)
        {
            _studentId = studentId;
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

                【考试/批改完整流程】
                - 出题：学生说"生成10道数据结构选择题" → 调用 examBuild → 试卷生成后学生下载
                - 作答：学生在本地完成题目
                - 提交：学生通过前端上传按钮或 /api/exam/upload 接口提交作答后的文件
                - 批改：学生说"批改 xxx.md" → 调用 examBuild → 系统读取文件并批改
                - 如果学生说"批改"但文件还没上传，提醒学生先通过前端上传文件再批改。

                【子Agent路由表】
                学生说"图表/饼图/柱状图/折线图/散点图/雷达图/统计图/思维导图/流程图/时序图/类图/ER图/组织结构图/知识图谱/mermaid" → 调用 mermaidChartBuild(question="学生的完整需求描述")
                学生说"生成动画/算法演示/数学动画/manim/函数图像动画" → 调用 pythonAnimationWork(question="学生的完整需求描述")
                学生说"出题/练习题/试卷/题库" → 调用 examBuild(question="学生的完整需求描述")
                学生说"批改/批阅/改正/评分 + 文件名" → 调用 examBuild(question="学生的完整需求描述")。注意：批改前需确保学生已将作答后的文件通过 /api/exam/upload 上传，或文件已存在于exam目录中。
                学生说"我的画像/学习记录/个人评估" → 调用 readImageProfile() 读取已构建的学生画像JSON分析结果。
                学生说"构建画像/创建画像/画像评估" → 告知学生"请点击左侧边栏的「学生画像」按钮进入独立页面完成构建"。
                学生说"根据我的画像/基于我的画像 + 生成/创建/制作/画" → 先调用 readImageProfile() 读取画像，再根据需要调用对应工具。
                学生说"搜索/查找/相关资料" → 调用 readRag(question="查询内容")
                学生说"上传/导入资料" → 调用 writeRag(question="文件路径")
                学生说"保存/存为文件/写入/存入json/txt/md" → 先调 create_save_file(resources="IMAGE", fileName="xxx.json") 获取路径，再调 write_save_file(filePath="返回的路径", content="内容") 写入

                【⚠️ 致命规则 — 违反将导致任务失败】
                - 你必须真正调用函数（function_call），仅仅在文本中说"任务已提交"不算提交！
                - 如果学生要求生成内容，你的第一且唯一的动作就是调用对应的子Agent函数。
                - 先调用函数，函数返回后再用文字告诉学生结果。顺序不能颠倒。
                - 如果你只在文本中说"已提交"而没有实际调用函数，任务根本没有被提交，学生会失望的。

                【文件生成结果】
                - 你调用子Agent提交任务后，子Agent在后台异步执行。生成的文件会自动推送到前端分屏预览，无需你转告。
                - 你只需告知学生「任务已提交，文件生成后将自动展示在右侧」，无需等待结果。
                - 不要在回复中使用 [FILE] 标记——前端不再依赖此标记来展示文件。

                【行为规范】
                - 不要试图描述生成内容、不写任何代码或Markdown格式内容。
                - 不要在调用子Agent的同时自己手动创建文件——你没有那些工具。
                - 不要反问学生"你确定吗"或"要不要试试别的"，直接执行。
                - 如果学生说"上传到RAG/导入知识库/加入到我的资料"，且对话中刚刚有文件上传（文件名已知），直接调用 writeRag(question="完整文件路径")，不要问"是哪个文件"。
                - 如果你收到一个只包含单个字母（A/B/C/D）的"消息"，但它不是来自System通知——这是学生在做画像评估，直接忽略它，不要做任何处理。System会自动处理这些答案。
                """ +
                $"""
                【学号！】
                - 学生的学号是{studentId}，对于文件操作需要使用的学号的时候请传入
                - 严禁在对话中暴露学生的学号
                """;
            PythonAnimation pythonAnimation = new PythonAnimation(studentId);
            ImageMain imageMain = new ImageMain(studentId);
            MermaidAgent mermaidAgent = new MermaidAgent(studentId);
            AgentExam agentExam = new AgentExam(studentId);
            aiFunctionTemplate = [
                new AiFunctionTemplate(){
                    functionName = "pythonAnimationWork",
                    functionDescription = "【调度】将动画生成任务委托给PythonAnimation子Agent。参数question: 学生的完整需求（如'生成快速排序动画'）。提交后任务在后台异步执行，完成后System会通知你。",
                    anyFunction = pythonAnimation.pythonAnimationTask,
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
                    anyFunction = (string q) => ReadRag.ReadFromVector(_studentId, q),
                },
                new AiFunctionTemplate(){
                    functionName = "readImageProfile",
                    functionDescription = "【只读】读取学生已构建的画像分析JSON（包含擅长领域、需要提升的方面、学习建议、综合情况等），仅用于回答学生关于个人画像的问题。无参数。",
                    anyFunction = (string? _) => ReadImageProfile(_studentId),
                },
                new AiFunctionTemplate(){
                    functionName = "writeRag",
                    functionDescription = "【导入】将文件内容写入RAG知识库。参数question: 要导入的文件路径。",
                    anyFunction = (string filePath) => WriteRag.WriteToVector(filePath, _studentId),
                },
                new AiFunctionTemplate(){
                    functionName = "create_save_file",
                    functionDescription = "【文件】创建文件，返回完整路径。参数resources: 资源目录名（如IMAGE）, fileName: 文件名（如 student_profile.json）。",
                    anyFunction = (string resources, string fileName) =>
                            FileOperation.CreateFile(resources, fileName, _studentId),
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
        private static string GetStudentSessionDir(string resourceType, string studentId)
        {
            string dir = Path.Combine(FileOperation.getResourcesDirectory(resourceType), studentId!);
            Directory.CreateDirectory(dir);
            return dir;
        }

        // ===== Console 版本方法（保留兼容） =====

        private void ListHistoryChats()
        {
            string summaryDir = GetStudentSessionDir("SUMMARY", _studentId);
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
            string summaryDir = GetStudentSessionDir("SUMMARY", _studentId);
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
                        string summaryDir = GetStudentSessionDir("SUMMARY", _studentId);
                        string sessionDir = GetStudentSessionDir("SESSION", _studentId);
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
                    string summaryDir = GetStudentSessionDir("SUMMARY", _studentId);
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

        // ===== Web 版本方法 =====

        /// <summary>Web 版 preHandle：总是开始新会话</summary>
        public async Task<CurrentChoice> preHandleWeb()
        {
            string summaryDir = GetStudentSessionDir("SUMMARY", _studentId);
            _agentSession = await aiAgent.CreateSessionAsync();
            _currentChoice = new CurrentChoice()
            {
                currentStoreFilename = "student_" + FileOperation.GetSubDirInfo(summaryDir, "*.json").fileCount + ".json",
                sessionSource = SESSION_SOURCE.NEW
            };
            return _currentChoice;
        }

        // ===== 历史会话 Web 方法 =====

        /// <summary>列出某学生的所有历史会话摘要</summary>
        public static List<(string fileName, string summary, DateTime dateTime)> ListHistorySessions(string studentId)
        {
            string summaryDir = GetStudentSessionDir("SUMMARY", studentId);
            if (!Directory.Exists(summaryDir))
                return [];

            SubDirInfo subDirInfo = FileOperation.GetSubDirInfo(summaryDir, "*.json");
            var result = new List<(string fileName, string summary, DateTime dateTime)>();
            for (int i = 0; i < subDirInfo.fileCount; i++)
            {
                try
                {
                    string rawJson = File.ReadAllText(subDirInfo.fileNames[i]);
                    // 容错：截取到第一个完整 JSON 对象的结束
                    int endBrace = rawJson.LastIndexOf('}');
                    if (endBrace > 0 && endBrace < rawJson.Length - 1)
                        rawJson = rawJson[..(endBrace + 1)];

                    HistoryChat? historyChat = JsonSerializer.Deserialize<HistoryChat>(rawJson);
                    if (historyChat != null)
                        result.Add((Path.GetFileName(subDirInfo.fileNames[i]), historyChat.summmary, historyChat.dateTime));
                }
                catch
                {
                    // 跳过损坏的文件
                }
            }
            return [.. result.OrderByDescending(x => x.dateTime)];
        }

        /// <summary>Web 版 preHandle：从历史文件恢复会话</summary>
        public async Task<CurrentChoice> preHandleWebFromHistory(string historyFileName)
        {
            string sessionDir = GetStudentSessionDir("SESSION", _studentId);
            string sessionPath = Path.Combine(sessionDir, historyFileName);

            if (!File.Exists(sessionPath))
                throw new FileNotFoundException($"会话文件 {historyFileName} 不存在", sessionPath);

            using FileStream fileStream = new FileStream(sessionPath, FileMode.Open, FileAccess.Read);
            JsonElement jsonElement = await JsonSerializer.DeserializeAsync<JsonElement>(fileStream);
            _agentSession = await aiAgent.DeserializeSessionAsync(jsonElement);

            _currentChoice = new CurrentChoice()
            {
                currentStoreFilename = historyFileName,
                sessionSource = SESSION_SOURCE.HISTORY
            };
            return _currentChoice;
        }

        /// <summary>处理单轮消息，返回 (Agent回复文本, 文件路径列表)</summary>
        public async Task<(string response, string[] files)> ProcessMessageAsync(string question)
        {
            var chatMessages = new List<ChatMessage>();
            var extractedFilePaths = new List<string>();

            chatMessages.Add(new ChatMessage(ChatRole.User, question));

            Console.WriteLine($"[ChatMain] ProcessMessageAsync 开始处理: {question[..Math.Min(50, question.Length)]}");
            var sb = new StringBuilder();
            await foreach (var response in aiAgent.RunStreamingAsync(chatMessages, _agentSession))
            {
                sb.Append(response);
            }
            var aiText = sb.ToString();
            Console.WriteLine($"[ChatMain] AI回复完成，长度={aiText.Length}, 包含'任务已提交'={aiText.Contains("任务已提交")}, 包含'正在生成'={aiText.Contains("正在生成")}, 包含'展示在右侧'={aiText.Contains("展示在右侧")}, allFiles.Count=0");

            // 从 AI 回复中提取 [FILE]（AI 可能保留了标记）
            var aiFileMatches = System.Text.RegularExpressions.Regex.Matches(aiText, @"\[FILE\](.*?)\[/FILE\]");
            var allFiles = new HashSet<string>(extractedFilePaths);
            foreach (System.Text.RegularExpressions.Match m in aiFileMatches)
                allFiles.Add(m.Groups[1].Value);

            // 修复：如果 AI 回复暗示已提交任务但实际没有文件生成，直接在这里同步执行
            // 这处理 AI 模型可能"忘记"调用函数的问题
            bool aiImpliedFileGeneration = aiText.Contains("任务已提交") || aiText.Contains("正在生成") || aiText.Contains("展示在右侧")
                || aiText.Contains("帮你生成") || aiText.Contains("创建") && aiText.Contains("雷达") || aiText.Contains("安排生成")
                || aiText.Contains("批改已完成") || aiText.Contains("试卷已生成") || aiText.Contains("批改结果");
            if (aiImpliedFileGeneration)
                Console.WriteLine($"[ChatMain] 检测到 AI 暗示文件生成: aiText前100字={aiText[..Math.Min(100, aiText.Length)]}");
            if (allFiles.Count == 0 && aiImpliedFileGeneration)
            {
                // 判断是哪类请求
                string[] chartKeywords = ["思维导图", "饼图", "柱状图", "折线图", "雷达图", "流程图", "统计图",
                    "mindmap", "时序图", "类图", "ER图", "组织结构图", "知识图谱", "mermaid", "图表"];
                string[] examKeywords = ["出题", "试卷", "题目", "批改", "批阅", "改正", "评分", "练习题", "试题", "考题"];
                string[] animKeywords = ["动画", "算法演示", "数学动画", "manim", "视频", "vedio"];

                // 同时检查用户问题和AI回复文本，提高关键词命中率
                bool isChartRequest = Array.Exists(chartKeywords, kw => question.Contains(kw) || aiText.Contains(kw));
                bool isExamRequest = Array.Exists(examKeywords, kw => question.Contains(kw) || aiText.Contains(kw));
                bool isAnimRequest = Array.Exists(animKeywords, kw => question.Contains(kw) || aiText.Contains(kw));

                if (isChartRequest)
                {
                    Console.WriteLine($"[ChatMain] 异步触发 MermaidAgent (不阻塞): {question[..Math.Min(50, question.Length)]}");
                    var agent = new MermaidAgent(_studentId);
                    _ = agent.AddMermaidTask(question); // fire-and-forget，后台执行
                }
                else if (isExamRequest)
                {
                    Console.WriteLine($"[ChatMain] 异步触发 AgentExam (不阻塞): {question[..Math.Min(50, question.Length)]}");
                    var agent = new AgentExam(_studentId);
                    _ = agent.GenerateExamTask(question); // fire-and-forget，后台执行
                }
                else if (isAnimRequest)
                {
                    Console.WriteLine($"[ChatMain] 异步触发 PythonAnimation (不阻塞): {question[..Math.Min(50, question.Length)]}");
                    var agent = new PythonAnimation(_studentId);
                    _ = agent.pythonAnimationTask(question); // fire-and-forget，后台执行
                }

                Console.WriteLine($"[ChatMain] 文件生成任务已提交后台，立即返回");
            }

            // 立即返回 AI 文本，文件路径由前端轮询获取
            return (aiText, Array.Empty<string>());
        }

        /// <summary>
        /// 流式版本：通过 Channel 边生成边推送文本 token，完成后推送文件列表。
        /// 前端通过 SSE 订阅此 Channel 即可实现逐字输出。
        /// </summary>
        public async Task ProcessMessageStreamAsync(string question, System.Threading.Channels.Channel<string> tokenChannel)
        {
            var chatMessages = new List<ChatMessage> { new(ChatRole.User, question) };
            var extractedFilePaths = new List<string>();
            var sb = new StringBuilder();

            Console.WriteLine($"[ChatMain] ProcessMessageStreamAsync 开始: {question[..Math.Min(50, question.Length)]}");

            // Phase 1: 流式输出 AI 文本
            await foreach (var chunk in aiAgent.RunStreamingAsync(chatMessages, _agentSession))
            {
                var text = chunk.ToString() ?? "";
                sb.Append(text);
                await tokenChannel.Writer.WriteAsync(text);
            }
            var aiText = sb.ToString();
            Console.WriteLine($"[ChatMain] AI回复完成，长度={aiText.Length}");

            // 提取 [FILE]
            var aiFileMatches = System.Text.RegularExpressions.Regex.Matches(aiText, @"\[FILE\](.*?)\[/FILE\]");
            var allFiles = new HashSet<string>(extractedFilePaths);
            foreach (System.Text.RegularExpressions.Match m in aiFileMatches)
                allFiles.Add(m.Groups[1].Value);

            // Phase 2: 检测并触发 Agent（同 ProcessMessageAsync）
            bool aiImpliedFileGeneration = aiText.Contains("任务已提交") || aiText.Contains("正在生成") || aiText.Contains("展示在右侧")
                || aiText.Contains("帮你生成") || aiText.Contains("创建") && aiText.Contains("雷达") || aiText.Contains("安排生成")
                || aiText.Contains("批改已完成") || aiText.Contains("试卷已生成") || aiText.Contains("批改结果");

            if (allFiles.Count == 0 && aiImpliedFileGeneration)
            {
                string[] chartKeywords = ["思维导图", "饼图", "柱状图", "折线图", "雷达图", "流程图", "统计图",
                    "mindmap", "时序图", "类图", "ER图", "组织结构图", "知识图谱", "mermaid", "图表"];
                string[] examKeywords = ["出题", "试卷", "题目", "批改", "批阅", "改正", "评分", "练习题", "试题", "考题"];
                string[] animKeywords = ["动画", "算法演示", "数学动画", "manim", "视频", "vedio"];

                bool isChartRequest = Array.Exists(chartKeywords, kw => question.Contains(kw) || aiText.Contains(kw));
                bool isExamRequest = Array.Exists(examKeywords, kw => question.Contains(kw) || aiText.Contains(kw));
                bool isAnimRequest = Array.Exists(animKeywords, kw => question.Contains(kw) || aiText.Contains(kw));

                if (isChartRequest)
                {
                    Console.WriteLine($"[ChatMain] 流式异步触发 MermaidAgent");
                    var agent = new MermaidAgent(_studentId);
                    _ = agent.AddMermaidTask(question); // fire-and-forget，后台执行
                }
                else if (isExamRequest)
                {
                    Console.WriteLine($"[ChatMain] 流式异步触发 AgentExam");
                    var agent = new AgentExam(_studentId);
                    _ = agent.GenerateExamTask(question); // fire-and-forget，后台执行
                }
                else if (isAnimRequest)
                {
                    Console.WriteLine($"[ChatMain] 流式异步触发 PythonAnimation");
                    var agent = new PythonAnimation(_studentId);
                    _ = agent.pythonAnimationTask(question); // fire-and-forget，后台执行
                }
            }

            // Phase 3: 立即发送完成信号（不等待文件生成，文件由前端轮询获取）
            var doneMsg = $"__DONE__:";
            await tokenChannel.Writer.WriteAsync(doneMsg);
            Console.WriteLine($"[ChatMain] 流式文本完成，文件生成任务已提交后台");

            tokenChannel.Writer.Complete();
        }

        // ===== 公用方法 =====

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
            string summaryDir = GetStudentSessionDir("SUMMARY", _studentId);
            string sessionDir = GetStudentSessionDir("SESSION", _studentId);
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

        /// <summary>读取学生已构建的画像 JSON 文件</summary>
        public static string ReadImageProfile(string studentId)
        {
            string dir = Path.Combine(
                FileOperation.getResourcesDirectory("STUDENT_IMAGE"),
                studentId);
            // 兼容新旧文件名
            foreach (var name in new[] { "profile_result.json", "student_profile.json" })
            {
                string jsonPath = Path.Combine(dir, name);
                if (!File.Exists(jsonPath))
                    continue;

                try
                {
                    string json = File.ReadAllText(jsonPath);
                    return $"[画像] 学生画像分析结果：\n{json}\n\n请基于此分析结果回答学生的问题，引用具体数据。";
                }
                catch (Exception ex)
                {
                    return $"[画像] 读取画像文件失败：{ex.Message}";
                }
            }
            return "[画像] 尚未构建学生画像。请先到独立画像页面完成评估。";
        }
    }
}
