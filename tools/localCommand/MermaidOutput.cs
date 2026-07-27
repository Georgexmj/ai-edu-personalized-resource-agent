﻿﻿﻿﻿﻿using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace A3.tools.localCommand
{
    public class MermaidOutput
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

        public static string GenerateMermaid(string mmdFile, string outputFile)
        {
            string fullDirectory = Path.Combine(Program.EXE_DIR, @"../../../resources/mermaidGraph", Program.currentStudent.studentId!);
            if (!Directory.Exists(fullDirectory))
            {
                Directory.CreateDirectory(fullDirectory);
            }

            string outputPath = Path.Combine(fullDirectory, outputFile);

            var psi = new ProcessStartInfo
            {
                FileName = @"E:\Program Files\nodejs\node.exe",
                Arguments = $"\"E:\\Nodejs\\node_global\\node_modules\\@mermaid-js\\mermaid-cli\\src\\cli.js\" -i \"{mmdFile}\" -o \"{outputPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            process.OutputDataReceived += (_, e) => { if (e.Data != null) stdout.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) stderr.AppendLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            if (!process.WaitForExit((int)Timeout.TotalMilliseconds))
            {
                process.Kill(entireProcessTree: true);
                return "FAILED: mmdc 渲染超时（超过2分钟）";
            }

            if (process.ExitCode != 0)
            {
                return $"FAILED: mmdc 渲染失败 (ExitCode={process.ExitCode})\n{stderr}";
            }

            if (!File.Exists(outputPath))
            {
                return $"PARTIAL: mmdc 已完成但未找到输出文件: {outputPath}";
            }

            return $"SUCCESS: 图片已生成 → {outputPath}";
        }
    }
}
