using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using A3.agent;

namespace A3.tools.fileOperation
{
    public class SubDirInfo
    {
        public required int fileCount { get; init; }
        public required List<string> fileNames { get; init; }
    }
    public enum Resources{
        [Description("the video directory under the resources directory")]
        VIDEO,
        [Description("the pythonSource directory under the resources directory")]
        PYTHON_SOURCE,
        [Description("the studentImage directory")]
        STUDENT_IMAGE,
        [Description("student Rag")]
        STUDENT_RAG,
        [Description("mermaid graph")]
        MERMAID_GRAPH,
        [Description("mermaid source")]
        MERMAID_SOURCE,
        [Description("exam")]
        EXAM,
    };
    public enum Memory
    {
        [Description("agent session")]
        SESSION,
        [Description("summary for history chat")]
        SUMMARY
    }
    public class FileOperation
    {
        /// <summary>将字符串解析为 Resources 或 Memory 枚举，供 AI 函数调用使用</summary>
        private static Enum ParseResourcesString(string resources)
        {
            if (Enum.TryParse<Resources>(resources, true, out Resources res))
                return res;
            if (Enum.TryParse<Memory>(resources, true, out Memory mem))
                return mem;
            throw new Exception($"无法识别的资源类型: '{resources}'，有效值: VIDEO, PYTHON_SOURCE, STUDENT_IMAGE, STUDENT_RAG, MERMAID_GRAPH, MERMAID_SOURCE, EXAM, SESSION, SUMMARY");
        }

        private static SubDirInfo ComputeSubDirInfo(DirectoryInfo directoryInfo, string regex)
        {
            int totalFile = 0;
            totalFile += directoryInfo.GetFiles(regex).Length;
            List<string> fileNames = directoryInfo.GetFiles(regex).Select(x => { return x.FullName; }).ToList();
            foreach(var subDirectory in directoryInfo.GetDirectories())
            {
                totalFile = ComputeSubDirInfo(subDirectory,regex).fileCount;
                fileNames.AddRange(ComputeSubDirInfo(subDirectory, regex).fileNames);
            }
            return new SubDirInfo() { fileCount = totalFile ,fileNames = fileNames};
        }
        public static SubDirInfo GetSubDirInfo(string directoryPath,string regex = ".*")
        {
            if (!Directory.Exists(directoryPath))
            {
                throw new Exception("This is not effective directory path");
            }
            DirectoryInfo directoryInfo = new DirectoryInfo(directoryPath);
            return ComputeSubDirInfo(directoryInfo,regex);
        }

        public static string getResourcesDirectory(string resources)
        {
            Enum parsed = ParseResourcesString(resources);

            string sub_directory = parsed switch
            {
                Resources.VIDEO => "video",
                Resources.PYTHON_SOURCE => "pythonSource",
                Resources.STUDENT_IMAGE => "studentImage",
                Resources.STUDENT_RAG => "studentRag",
                Resources.MERMAID_GRAPH => "mermaidGraph",
                Resources.MERMAID_SOURCE => "mermaidSource",
                Resources.EXAM => "exam",
                Memory.SUMMARY => "summary",
                Memory.SESSION => "session",
                _ => throw new Exception($"no resources this")
            };

            if (parsed.GetType() == typeof(Resources))
                return Path.Combine(Program.EXE_DIR, @"../../../resources",sub_directory);
            else if (parsed.GetType() == typeof(Memory))
                return Path.Combine(Program.EXE_DIR, @"../../../memory", sub_directory);
            throw new Exception("No effective enum");
        }

        public static string CreateFile(string resources, string fileName)
        {
            Enum parsed = ParseResourcesString(resources);

            fileName = parsed switch
            {
                Resources.STUDENT_RAG or Resources.EXAM => fileName.LastIndexOf('.') == -1 || fileName.Substring(fileName.LastIndexOf('.'), 3) != ".md" ?
                                            fileName += ".md" : fileName,
                Resources.PYTHON_SOURCE => fileName.LastIndexOf('.') == -1 || fileName.Substring(fileName.LastIndexOf('.'), 3) != ".py" ?
                                            fileName += ".py" : fileName,
                Resources.VIDEO => fileName.LastIndexOf('.') == -1 || fileName.Substring(fileName.LastIndexOf('.'), 4) != ".mp4" ?
                                            fileName += ".mp4" : fileName,
                Resources.STUDENT_IMAGE or Memory.SESSION or Memory.SUMMARY => fileName.LastIndexOf('.') == -1 || fileName.Substring(fileName.LastIndexOf('.'), 5) != ".json" ?
                                            fileName += ".json" : fileName,
                Resources.MERMAID_SOURCE => fileName.LastIndexOf(".") == -1 || fileName.Substring(fileName.LastIndexOf('.'), 3) != ".mmd" ?
                                            fileName += ".mmd" : fileName,
                Resources.MERMAID_GRAPH => fileName.LastIndexOf(".") == -1 || fileName.Substring(fileName.LastIndexOf('.'), 4) != ".png" ?
                                            fileName += ".png" : fileName,

                _ => throw new Exception("no support media")
            };
            string resourceFile = Path.Combine(getResourcesDirectory(resources), Program.currentStudent.studentId!);
            string fullPath = Path.Combine(resourceFile, fileName);
            try
            {
                string? dir = Path.GetDirectoryName(fullPath);
                if (dir != null && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                using (File.Create(fullPath)) { }
            }catch(Exception e)
            {
                throw new Exception(e.Message);
            }
            return fullPath;
        }

        public static void WriteFile(string filePath, string content)
        {
            File.WriteAllText(filePath, content);
        }
    }
}
