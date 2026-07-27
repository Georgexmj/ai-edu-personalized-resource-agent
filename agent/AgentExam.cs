using A3.middleware;
using A3.tasks;
using A3.tools.fileOperation;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.agent
{
    public class AgentExam : AgentBase
    {
        // ===== Session 机制 =====
        private static readonly Dictionary<string, ExamSession> _sessions = new();
        private string _currentSessionId = "";

        public record ExamSession(string SessionId, string LastFileName, string LastFilePath, string LastTaskType, DateTime CreatedAt);

        /// <summary>根据 sessionId 获取历史会话，用于跨调用查找上次生成的文件</summary>
        public static ExamSession? GetSession(string sessionId)
            => _sessions.TryGetValue(sessionId, out var s) ? s : null;

        /// <summary>获取最近一次会话</summary>
        public static ExamSession? GetLatestSession()
            => _sessions.Values.OrderByDescending(s => s.CreatedAt).FirstOrDefault();

        public AgentExam()
        {
            _currentSessionId = Guid.NewGuid().ToString("N")[..8];
            instructions = """
                你是一个题目生成与批改Agent。

                【重要：先判断任务类型】
                如果请求中包含"批改"/"修改"/"改正"/"批阅"/"评分"→ 执行 === 批改答案 === 流程
                如果请求中包含"生成"/"出题"/"创建"/"出一套"→ 执行 === 生成练习题 === 流程
                如果请求只说文件名（如"xxx.md"）不带生成关键词 → 默认执行批改流程

                === 生成练习题 ===
                步骤1: 调用 get_exam_directory(resources=EXAM) 获取题目输出目录
                步骤2: 调用 create_file(resources=EXAM, fileName="xxx.md") 创建文件，返回完整路径
                步骤3: 调用 write_file(filePath="步骤2的路径", content="完整的Markdown题目内容") 写入题目
                步骤4: 【必须】调用 save_session(fileName="你创建的文件名", filePath="步骤2返回的完整路径", taskType="generate") 保存会话记录

                === 批改答案 ===
                【强制】批改流程必须严格走完全部6步，绝对不允许中途停止！
                步骤A: 调用 get_exam_directory(resources=EXAM) 获取exam目录（仅用于参考，不要直接传给read_lines！）
                步骤B: 调用 get_session(sessionId=null) 获取最新会话信息。返回的文本中一定包含"路径="字段，请提取"="后面的完整路径作为文件路径。如果返回"未找到任何会话记录"，直接告知用户并停止，不要猜测路径。
                步骤C: 调用 read_lines(fileName="步骤B提取的完整文件路径，注意是.md文件不是目录") 读取文件所有行
                步骤D: 答题区空白也要处理！你是题目专家，读取题目后自己判断正确答案。答题区无论是______还是已有学生答案，都要替换为正确答案。调用 correct_answer(updateLists=[{number=答题区行号, line="正确答案内容"}] , fileName="步骤B的文件路径")
                步骤E: 调用 add_comment(linesList=[{number=题目起始行号, line="解析批注"}] , fileName="步骤B的文件路径") 在每道题上方添加解析
                步骤F: 【必须】调用 save_session(fileName="文件名", filePath="步骤B的文件路径", taskType="grade") 保存会话

                【题目格式要求】
                - 使用Markdown格式，标题用 #
                - 每道题包含：题号、题目描述、选项(选择题)/答题区(填空题)
                - 必须有明确的"答题区"（如：`> **答题区（请填写选项字母）：** ______`）
                - 【严禁】不要在生成的试卷中包含答案、解析或任何形式的参考答案！包括HTML注释！

                【批改核心规则】
                - 答题区空白不是放弃的理由！你必须作为题目专家自行判断正确答案并填入。
                - 每道题都要给解析：这道题考察什么知识，正确答案是什么，为什么。
                - 全部完成后报告统计：共X题，得分Y分。
                - 批改完必须调用 save_session，否则任务不算完成。
                """;
            aiFunctionTemplate = [
                new AiFunctionTemplate() { anyFunction = FileOperation.getResourcesDirectory, functionName = "get_exam_directory",
                    functionDescription = "获取题目输出目录的绝对路径。参数resources: 使用EXAM获取exam目录路径" },
                new AiFunctionTemplate() { anyFunction = FileOperation.CreateFile, functionName = "create_file",
                    functionDescription = "在exam目录创建.md文件。参数resources: EXAM, fileName: 文件名。返回完整路径" },
                new AiFunctionTemplate() { anyFunction = FileOperation.WriteFile, functionName = "write_file",
                    functionDescription = "写入内容到文件。参数filePath: 文件完整路径, content: Markdown格式的题目内容" },
                new AiFunctionTemplate() { anyFunction = FileContent.GetLineInfos, functionName = "read_lines",
                    functionDescription = "读取文件的每一行。参数fileName: 必须是.md文件的完整路径，不能是目录！返回每项含number(行号,从0开始)和line(内容)" },
                new AiFunctionTemplate() { anyFunction = FileContent.UpdateSingle, functionName = "correct_answer",
                    functionDescription = "修改指定行内容。参数updateLists: 要修改的行号列表, fileName: 完整文件路径" },
                new AiFunctionTemplate() { anyFunction = FileContent.AddComment, functionName = "add_comment",
                    functionDescription = "在指定行上方添加批注。参数linesList: 行号和批注内容列表, fileName: 完整文件路径" },
                new AiFunctionTemplate() { anyFunction = GetSessionInfo, functionName = "get_session",
                    functionDescription = "获取会话信息。参数sessionId: 留空获得最新会话。返回结果中【完整文件路径(用于read_lines)】后面的内容就是文件路径，直接复制使用。" },
                new AiFunctionTemplate() { anyFunction = SaveSession, functionName = "save_session",
                    functionDescription = "保存当前会话信息。参数fileName: 文件名, filePath: 完整路径, taskType: generate或grade。生成/批改完成后必须调用此函数" }
            ];
            middleware = Middleware.generalMiddleware;
            toBuild();
        }

        /// <summary>保存当前会话</summary>
        public string SaveSession(string fileName, string filePath, string taskType)
        {
            _sessions[_currentSessionId] = new ExamSession(_currentSessionId, fileName, filePath, taskType, DateTime.Now);
            return $"会话 {_currentSessionId} 已保存: {taskType} → {fileName}";
        }

        /// <summary>获取会话信息（工具函数，供LLM调用）</summary>
        public string GetSessionInfo(string? sessionId)
        {
            ExamSession? session = null;
            if (!string.IsNullOrEmpty(sessionId))
                _sessions.TryGetValue(sessionId, out session);
            else
                session = _sessions.Values.OrderByDescending(s => s.CreatedAt).FirstOrDefault();

            if (session == null)
                return "未找到任何会话记录。请先执行生成操作。";

            return $"会话ID: {session.SessionId}\n文件名: {session.LastFileName}\n完整文件路径（请直接用于read_lines）: {session.LastFilePath}\n任务类型: {session.LastTaskType}\n时间: {session.CreatedAt:HH:mm:ss}";
        }

        public async Task GenerateExamAsync(string question)
        {
            await aiAgent.RunAsync(question);
            var session = GetSession(_currentSessionId);
            var fileName = session?.LastFileName ?? "未知文件";
            var taskType = session?.LastTaskType ?? "generate";

            // 判断是批改还是生成，用不同的通知消息
            bool isGrade = question.Contains("批改") || question.Contains("修改") ||
                           question.Contains("改正") || question.Contains("批阅") ||
                           question.Contains("评分") || taskType == "grade";

            if (isGrade)
                AsyncToolMess.SetMessage($"批改已完成: {fileName}（会话: {_currentSessionId}）");
            else
                AsyncToolMess.SetMessage($"试卷已生成: {fileName}（会话: {_currentSessionId}）");
        }

        public async Task GenerateExamTask(string question)
        {
            bool isGrade = question.Contains("批改") || question.Contains("修改") ||
                           question.Contains("改正") || question.Contains("批阅") ||
                           question.Contains("评分");
            string msg = isGrade
                ? $"批改已完成（会话: {_currentSessionId}）"
                : $"试卷已生成（会话: {_currentSessionId}）";

            await AsyncChannel.channel.Writer.WriteAsync(
                new SimpleTask(Guid.NewGuid().ToString(), question,
                    msg,
                    q => GenerateExamAsync((string)q!)));
        }
    }
}
