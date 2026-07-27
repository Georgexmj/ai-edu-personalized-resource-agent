using A3.middleware;
using A3.tasks;
using A3.tools.fileOperation;
using A3.tools.localCommand;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace A3.agent
{
    public class MermaidAgent : AgentBase
    {
        private readonly string _studentId;

        public MermaidAgent(string studentId)
        {
            _studentId = studentId;
            instructions = """
                你是一个Mermaid图表代码生成器。根据用户需求，直接输出完整的Mermaid代码。

                【规则】
                - 只输出Mermaid代码块，不要任何解释、描述或步骤说明
                - 输出格式必须严格遵循：```mermaid 开头，``` 结尾
                - 思维导图用 mindmap 类型
                - 饼图用 pie 类型
                - 雷达图用 graph TD + 自定义节点（Mermaid原生不支持雷达图，用横向柱状图 graph LR 替代，每个维度用 subgraph 表示分数）
                - 流程图用 graph TD 或 flowchart
                - 时序图用 sequenceDiagram
                - 类图用 classDiagram

                【输出格式示例】
                ```mermaid
                mindmap
                  root((主题))
                    分支1
                      子分支A
                      子分支B
                    分支2
                      子分支C
                ```

                【重要】不要输出除代码块以外的任何内容！
                """;
            // 不再注册工具函数 — AI 直接输出代码，C# 负责文件操作
            aiFunctionTemplate = [];
            toBuild();
        }

        /// <summary>从AI输出中提取 mermaid 代码块</summary>
        private static string? ExtractMermaidCode(string text)
        {
            // 匹配 ```mermaid ... ``` 代码块
            var match = Regex.Match(text, @"```mermaid\s*\n(.*?)```", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value.Trim();
            
            // 兜底：匹配 ``` ... ``` 任意代码块
            match = Regex.Match(text, @"```\s*\n(.*?)```", RegexOptions.Singleline);
            if (match.Success)
                return match.Groups[1].Value.Trim();
            
            return null;
        }

        /// <summary>根据用户问题生成合适的文件名</summary>
        private static string GenerateFileName(string question)
        {
            // 从问题中提取关键词作为文件名
            string sanitized = Regex.Replace(question, @"[^\w\u4e00-\u9fff]", "_");
            sanitized = Regex.Replace(sanitized, @"_+", "_").Trim('_');
            if (sanitized.Length > 30)
                sanitized = sanitized[..30];
            if (string.IsNullOrEmpty(sanitized))
                sanitized = "mermaid_chart";
            return $"{sanitized}_{DateTime.Now:yyyyMMddHHmmss}.png";
        }

        public async Task<string> MermaidAgentRun(string question)
        {
            Console.WriteLine($"[MermaidAgent] 开始处理: {question[..Math.Min(50, question.Length)]}");
            
            // Step 1: 让 AI 生成 mermaid 代码
            var response = await aiAgent.RunAsync(question);
            string output = response.ToString() ?? "";
            Console.WriteLine($"[MermaidAgent] AI输出长度={output.Length}, 前150字={output[..Math.Min(150, output.Length)]}");
            
            string? mermaidCode = ExtractMermaidCode(output);
            if (string.IsNullOrEmpty(mermaidCode))
            {
                Console.WriteLine($"[MermaidAgent] 未能从AI输出中提取mermaid代码");
                AsyncToolMess.SetMessage("mermaid代码生成失败：AI未输出有效代码");
                return "";
            }
            Console.WriteLine($"[MermaidAgent] 提取到mermaid代码, 长度={mermaidCode.Length}");

            // Step 2: 创建 .mmd 源文件
            var sourceDir = FileOperation.getResourcesDirectory("MERMAID_SOURCE");
            var studentSourceDir = Path.Combine(sourceDir, _studentId);
            Directory.CreateDirectory(studentSourceDir);
            
            string fileName = GenerateFileName(question);
            string mmdFileName = Path.ChangeExtension(fileName, ".mmd");
            string mmdPath = Path.Combine(studentSourceDir, mmdFileName);
            File.WriteAllText(mmdPath, mermaidCode);
            Console.WriteLine($"[MermaidAgent] 源文件已创建: {mmdPath}");

            // Step 3: 渲染生成 PNG
            string pngFileName = fileName;
            string result = MermaidOutput.GenerateMermaid(mmdPath, pngFileName, _studentId);
            Console.WriteLine($"[MermaidAgent] 渲染结果: {result}");

            // Step 4: 提取文件路径
            string filePath = ExtractFilePath(result);
            if (!string.IsNullOrEmpty(filePath))
            {
                Console.WriteLine($"[MermaidAgent] 文件已生成: {filePath}");
                AsyncToolMess.AddPendingFile(_studentId, filePath);
                string notifyMsg = $"mermaid图片成功生成\n[FILE]{filePath}[/FILE]";
                AsyncToolMess.SetMessage(notifyMsg);
                return filePath;
            }
            
            Console.WriteLine($"[MermaidAgent] 渲染失败，无法提取文件路径");
            AsyncToolMess.SetMessage($"mermaid渲染失败: {result}");
            return "";
        }

        /// <summary>从文本中提取文件完整路径</summary>
        private static string ExtractFilePath(string text)
        {
            var match = Regex.Match(text, @"([A-Za-z]:\\[^\s\n\r,，。]+\.(png|mp4|md|py|json|mmd))", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : "";
        }

        public async Task AddMermaidTask(string question)
        {
            Console.WriteLine($"[MermaidAgent] AddMermaidTask 被调用, question: {question?[..Math.Min(50, question?.Length ?? 0)]}");
            var notifyMsg = "思维导图成功生成";
            await AsyncChannel.channel.Writer.WriteAsync(new SimpleTask(Guid.NewGuid().ToString(), question, notifyMsg, q => MermaidAgentRun((string)q!)));
            Console.WriteLine($"[MermaidAgent] 任务已写入 AsyncChannel");
        }
    }
}
