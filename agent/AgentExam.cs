using A3.middleware;
using A3.tasks;
using A3.tools.fileOperation;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace A3.agent
{
    public class AgentExam : AgentBase
    {
        private readonly string _studentId;

        // ===== Session 机制 =====
        private static readonly Dictionary<string, ExamSession> _sessions = new();
        private string _currentSessionId = "";

        public record ExamSession(string SessionId, string LastFileName, string LastFilePath, string LastTaskType, DateTime CreatedAt);

        public static ExamSession? GetSession(string sessionId)
            => _sessions.TryGetValue(sessionId, out var s) ? s : null;

        public static ExamSession? GetLatestSession()
            => _sessions.Values.OrderByDescending(s => s.CreatedAt).FirstOrDefault();

        public AgentExam(string studentId)
        {
            _studentId = studentId;
            _currentSessionId = Guid.NewGuid().ToString("N")[..8];
            instructions = """
                你是一个Markdown内容生成器，根据需求生成试卷或批改结果。

                【题型格式规范】
                - 使用Markdown格式，标题用 # 和 ##
                - 每道题包含：题号、题目描述、选项(选择题)/答题区(填空题)
                - 选择题用 A. B. C. D. 格式
                - 必须有"答题区"（如：`> **答题区：** ______`）

                【任务路由 — 先判断！】
                - 如果包含"批改"/"修改"/"改正"/"批阅"/"评分" → 你收到的是题目内容+批改要求，用下方批改格式输出
                - 如果包含"生成"/"出题"/"创建"/"出一套" → 用下方出题格式输出

                === 出题输出格式 ===
                只输出试卷Markdown内容，不要任何解释。格式：
                # 试卷标题
                ## 一、选择题
                1. 题目描述
                   A. 选项1
                   B. 选项2
                   C. 选项3
                   D. 选项4
                   > **答题区：** ______

                【严禁】不要包含答案、解析或任何参考答案！

                === 批改输出格式 ===
                只输出批改后的Markdown内容。在原题上方添加批注，在答题区填入正确答案：
                > **📝 解析：** 这道题考察xxx，正确答案是D因为xxx

                1. 题目描述
                   A. 选项1
                   ...
                   > **答题区：** D

                最后添加：
                > **📊 批改总结：** 共X题，正确答案Y题。

                【重要】只输出Markdown内容，不要任何额外说明！
                """;
            // 不再注册工具函数 — AI 直接输出内容，C# 负责文件操作
            aiFunctionTemplate = [];
            toBuild();
        }

        /// <summary>从问题中提取文件名</summary>
        private static string? ExtractFileName(string question)
        {
            var match = Regex.Match(question, @"([\w\u4e00-\u9fff\-]+\.(md|txt|json))", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>判断是否是批改请求</summary>
        private static bool IsGradeRequest(string question)
        {
            return question.Contains("批改") || question.Contains("修改") ||
                   question.Contains("改正") || question.Contains("批阅") || question.Contains("评分");
        }

        /// <summary>生成文件名</summary>
        private static string GenerateFileName(string question, string ext)
        {
            string sanitized = Regex.Replace(question, @"[^\w\u4e00-\u9fff]", "_");
            sanitized = Regex.Replace(sanitized, @"_+", "_").Trim('_');
            if (sanitized.Length > 30)
                sanitized = sanitized[..30];
            if (string.IsNullOrEmpty(sanitized))
                sanitized = "exam";
            return $"{sanitized}_{DateTime.Now:yyyyMMddHHmmss}.{ext}";
        }

        public async Task<string> GenerateExamAsync(string question)
        {
            Console.WriteLine($"[AgentExam] 开始处理: {question[..Math.Min(50, question.Length)]}");
            bool isGrade = IsGradeRequest(question);

            if (isGrade)
            {
                return await GradeExamAsync(question);
            }
            else
            {
                return await CreateExamAsync(question);
            }
        }

        /// <summary>出题流程：AI 生成试卷内容 → C# 写入文件</summary>
        private async Task<string> CreateExamAsync(string question)
        {
            // Step 1: AI 生成试卷内容
            var response = await aiAgent.RunAsync(question);
            string output = response.ToString() ?? "";
            Console.WriteLine($"[AgentExam] AI输出长度={output.Length}");

            // Step 2: 创建文件
            var examDir = FileOperation.getResourcesDirectory("EXAM");
            var studentExamDir = Path.Combine(examDir, _studentId);
            Directory.CreateDirectory(studentExamDir);

            string fileName = GenerateFileName(question, "md");
            string filePath = Path.Combine(studentExamDir, fileName);
            File.WriteAllText(filePath, output);
            Console.WriteLine($"[AgentExam] 试卷已创建: {filePath}");

            // Step 3: 保存会话并返回
            SaveSession(fileName, filePath, "generate");
            AsyncToolMess.AddPendingFile(_studentId, filePath);
            return filePath;
        }

        /// <summary>批改流程：C# 读取文件 → AI 批改 → C# 写回</summary>
        private async Task<string> GradeExamAsync(string question)
        {
            // Step 1: 尝试从问题中提取文件名或从会话获取路径
            string? fileName = ExtractFileName(question);
            string filePath;

            if (!string.IsNullOrEmpty(fileName))
            {
                var examDir = FileOperation.getResourcesDirectory("EXAM");
                filePath = Path.Combine(examDir, _studentId, fileName);
            }
            else
            {
                // 从最近会话获取
                var session = GetLatestSession();
                if (session == null || string.IsNullOrEmpty(session.LastFilePath))
                {
                    Console.WriteLine("[AgentExam] 无法确定要批改的文件");
                    AsyncToolMess.SetMessage("批改失败：请指定文件名（如\"批改 xxx.md\"），或先生成一份试卷。");
                    return "";
                }
                filePath = session.LastFilePath;
                fileName = session.LastFileName;
            }

            if (!File.Exists(filePath))
            {
                Console.WriteLine($"[AgentExam] 文件不存在: {filePath}");
                AsyncToolMess.SetMessage($"批改失败：文件 {fileName} 不存在。请先通过前台上传或生成试卷。");
                return "";
            }

            Console.WriteLine($"[AgentExam] 读取文件: {filePath}");
            string fileContent = File.ReadAllText(filePath);

            // Step 2: 让 AI 批改
            string gradePrompt = $"""
                以下是需要批改的试卷/练习题。请按照批改格式输出完整的批改结果。

                【原题内容】
                {fileContent}

                【批改要求】
                - 在每道题上方添加解析批注（> **📝 解析：** xxx）
                - 在答题区填入正确答案
                - 末尾添加批改总结（> **📊 批改总结：** 共X题，正确答案Y题）
                - 只输出完整的批改后Markdown，不要额外说明
                """;

            var gradeResponse = await aiAgent.RunAsync(gradePrompt);
            string correctedContent = gradeResponse.ToString() ?? "";
            Console.WriteLine($"[AgentExam] 批改完成，输出长度={correctedContent.Length}");

            // Step 3: 写入批改结果
            string correctedFileName = Path.GetFileNameWithoutExtension(fileName!) + "_corrected.md";
            string correctedPath = Path.Combine(Path.GetDirectoryName(filePath)!, correctedFileName);
            File.WriteAllText(correctedPath, correctedContent);
            Console.WriteLine($"[AgentExam] 批改结果已保存: {correctedPath}");

            SaveSession(correctedFileName, correctedPath, "grade");
            AsyncToolMess.AddPendingFile(_studentId, correctedPath);
            return correctedPath;
        }

        /// <summary>保存当前会话</summary>
        public string SaveSession(string fileName, string filePath, string taskType)
        {
            _sessions[_currentSessionId] = new ExamSession(_currentSessionId, fileName, filePath, taskType, DateTime.Now);
            return $"会话 {_currentSessionId} 已保存: {taskType} → {fileName}";
        }

        public async Task GenerateExamTask(string question)
        {
            Console.WriteLine($"[AgentExam] GenerateExamTask 被调用");
            bool isGrade = IsGradeRequest(question);
            string msg = isGrade
                ? $"批改已完成（会话: {_currentSessionId}）"
                : $"试卷已生成（会话: {_currentSessionId}）";

            await AsyncChannel.channel.Writer.WriteAsync(
                new SimpleTask(Guid.NewGuid().ToString(), question, msg,
                    q => GenerateExamAsync((string)q!)));
            Console.WriteLine($"[AgentExam] 任务已写入 AsyncChannel");
        }
    }
}
