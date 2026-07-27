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
    public class PythonAnimation : AgentBase
    {
        private readonly string _studentId;

        public PythonAnimation(string studentId)
        {
            _studentId = studentId;
            instructions = """
                你是一个Manim动画代码生成器。根据用户需求，直接输出完整的Manim Python代码。

                【规则】
                - 只输出Python代码块，不要任何解释、描述或步骤说明
                - 输出格式必须严格遵循：```python 开头，``` 结尾
                - 代码必须是完整可运行的Manim脚本（包含所有必要的import和Scene类）
                - 使用Manim Community Edition (manim) 的API
                - 示例结构：
                  from manim import *
                  class MyScene(Scene):
                      def construct(self):
                          # animation code here

                【重要】不要输出除代码块以外的任何内容！
                """;
            // 不再注册工具函数 — AI 直接输出代码，C# 负责文件操作
            aiFunctionTemplate = [];
            modelName = RuntimeConfig.ModelName;
            toBuild();
        }

        /// <summary>从AI输出中提取 Python 代码块</summary>
        private static string? ExtractPythonCode(string text)
        {
            var match = Regex.Match(text, @"```python\s*\n(.*?)```", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value.Trim();
            
            match = Regex.Match(text, @"```\s*\n(.*?)```", RegexOptions.Singleline);
            if (match.Success)
                return match.Groups[1].Value.Trim();
            
            return null;
        }

        /// <summary>根据用户问题生成合适的文件名</summary>
        private static string GenerateFileName(string question)
        {
            string sanitized = Regex.Replace(question, @"[^\w\u4e00-\u9fff]", "_");
            sanitized = Regex.Replace(sanitized, @"_+", "_").Trim('_');
            if (sanitized.Length > 30)
                sanitized = sanitized[..30];
            if (string.IsNullOrEmpty(sanitized))
                sanitized = "animation";
            return $"{sanitized}_{DateTime.Now:yyyyMMddHHmmss}";
        }

        public async Task<string> pyAnimationWork(string question)
        {
            Console.WriteLine($"[PythonAnimation] 开始处理: {question[..Math.Min(50, question.Length)]}");

            // Step 1: 让 AI 生成 Python 代码
            var response = await aiAgent.RunAsync(question);
            string output = response.ToString() ?? "";
            Console.WriteLine($"[PythonAnimation] AI输出长度={output.Length}, 前150字={output[..Math.Min(150, output.Length)]}");

            string? pythonCode = ExtractPythonCode(output);
            if (string.IsNullOrEmpty(pythonCode))
            {
                Console.WriteLine($"[PythonAnimation] 未能从AI输出中提取Python代码");
                AsyncToolMess.SetMessage("动画代码生成失败：AI未输出有效代码");
                return "";
            }
            Console.WriteLine($"[PythonAnimation] 提取到Python代码, 长度={pythonCode.Length}");

            // Step 2: 创建 .py 源文件
            var sourceDir = FileOperation.getResourcesDirectory("PYTHON_SOURCE");
            var studentSourceDir = Path.Combine(sourceDir, _studentId);
            Directory.CreateDirectory(studentSourceDir);

            string baseName = GenerateFileName(question);
            string pyFileName = Path.ChangeExtension(baseName, ".py");
            string pyPath = Path.Combine(studentSourceDir, pyFileName);
            File.WriteAllText(pyPath, pythonCode);
            Console.WriteLine($"[PythonAnimation] 源文件已创建: {pyPath}");

            // Step 3: 运行 Manim 生成视频
            string videoFileName = $"{Path.GetFileNameWithoutExtension(baseName)}.mp4";
            string result = AnimationCommand.GeneratoVideo(pyPath, videoFileName, _studentId);
            Console.WriteLine($"[PythonAnimation] 渲染结果: {result}");

            // Step 4: 提取视频文件路径
            string filePath = ExtractFilePath(result);
            if (!string.IsNullOrEmpty(filePath))
            {
                Console.WriteLine($"[PythonAnimation] 视频已生成: {filePath}");
                AsyncToolMess.AddPendingFile(_studentId, filePath);
                string notifyMsg = $"动画任务成功生成\n[FILE]{filePath}[/FILE]";
                AsyncToolMess.SetMessage(notifyMsg);
                return filePath;
            }

            Console.WriteLine($"[PythonAnimation] 渲染失败，无法提取文件路径");
            AsyncToolMess.SetMessage($"视频生成失败: {result}");
            return "";
        }

        private static string ExtractFilePath(string text)
        {
            var match = Regex.Match(text, @"([A-Za-z]:\\[^\s\n\r,，。]+\.(png|mp4|md|py|json|mmd))", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : "";
        }

        public async Task pythonAnimationTask(string question)
        {
            Console.WriteLine($"[PythonAnimation] pythonAnimationTask 被调用");
            var Id = Guid.NewGuid().ToString();
            await AsyncChannel.channel.Writer.WriteAsync(new SimpleTask(Id, question, "视频成功生成", q => pyAnimationWork((string)q!)));
            Console.WriteLine($"[PythonAnimation] 任务已写入 AsyncChannel");
        }
    }
}
