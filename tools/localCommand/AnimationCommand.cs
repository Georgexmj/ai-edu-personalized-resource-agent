using A3.tools.fileOperation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace A3.tools.localCommand
{
    public class AnimationCommand
    {
        /// <param name="sourceFile">.py 源文件完整路径</param>
        /// <param name="fileName">输出视频文件名（如 quick_sort.mp4），会自动存到 resources/video/{学号}/ 下</param>
        public static string GeneratoVideo(string sourceFile, string fileName, string studentId)
        {
            if (sourceFile.LastIndexOf('.') == -1 || (sourceFile[^3..] != ".py")
             || fileName.LastIndexOf('.') == -1 || (fileName[^4..] != ".mp4"))
            {
                return "ERROR: Invalid file formats. sourceFile must be .py, targetFile must be .mp4";
            }
            // 优先使用 manim 直接命令（PATH 中），否则尝试常见 conda 路径
            string runner;
            string runnerArgs;
            
            string[] condaPaths = [
                @"C:\Users\" + Environment.UserName + @"\anaconda3\Scripts\conda.exe",
                @"C:\ProgramData\anaconda3\Scripts\conda.exe",
                @"C:\Users\" + Environment.UserName + @"\miniconda3\Scripts\conda.exe",
            ];
            string? existingConda = Array.Find(condaPaths, File.Exists);
            
            if (existingConda != null)
            {
                runner = existingConda;
                runnerArgs = $"run -n base manim -ql \"{sourceFile}\" -a";
            }
            else
            {
                runner = "manim";
                runnerArgs = $"-ql \"{sourceFile}\" -a";
            }
            
            var psi = new ProcessStartInfo
            {
                FileName = runner,
                Arguments = runnerArgs,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            var stdoutBuilder = new StringBuilder();
            var stderrBuilder = new StringBuilder();
            
            using var process = new Process { StartInfo = psi };
            process.OutputDataReceived += (_, e) => { if (e.Data != null) stdoutBuilder.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) stderrBuilder.AppendLine(e.Data); };
            
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            
            bool finished = process.WaitForExit(5 * 60 * 1000); // 5分钟超时
            if (!finished)
            {
                process.Kill();
                return "FAILED: manim 渲染超时（超过5分钟）";
            }
            
            if (process.ExitCode != 0)
            {
                string err = stderrBuilder.ToString();
                string errPreview = err.Length > 500 ? err[..500] + "..." : err;
                return $"FAILED (exit={process.ExitCode}): {errPreview}";
            }
            
            // 找 media/videos/ 下 manim 生成的视频
            string scriptName = Path.GetFileNameWithoutExtension(sourceFile);
            string mediaDir = Path.Combine(A3Agent.EXE_DIR, @"../../../media", "videos", scriptName);
            if (Directory.Exists(mediaDir))
            {
                var mp4Files = Directory.GetFiles(mediaDir, "*.mp4", SearchOption.AllDirectories);
                var realVideos = mp4Files.Where(f => !f.Contains("partial_movie_files")).ToList();
                if (realVideos.Count > 0)
                {
                    // 复制到 resources/video/{学号}/ 下
                    string videoDir = FileOperation.getResourcesDirectory("VIDEO");
                    string studentDir = Path.Combine(videoDir, studentId);
                    Directory.CreateDirectory(studentDir);
                    string targetPath = Path.Combine(studentDir, fileName);
                    File.Copy(realVideos[0], targetPath, true);
                    return $"SUCCESS: Video saved to {targetPath}";
                }
            }
            string stdout = stdoutBuilder.ToString();
            return $"PARTIAL: manim exited 0 but no .mp4 found in {mediaDir}. stdout({stdout.Length}chars)";
        }
        
    }
}
