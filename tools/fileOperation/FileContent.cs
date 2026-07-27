using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace A3.tools.fileOperation
{

    public class LineInfo : IComparable<LineInfo>
    {
        private int _number;
        private string? _line;
        public required int number { get => _number; init => _number = value; }
        public required string? line { get => _line; init => _line = value; }

        public int CompareTo(LineInfo? other)
        {
            if (other == null) return 1;
            return _number.CompareTo(other._number);
        }
    }
    public class FileContent
    {
        public static List<LineInfo> GetLineInfos(string fileName)
        {
            List<LineInfo> lineInfos = new List<LineInfo>();
            string? line;
            int cnt = 0;
            using (var fs = new FileStream(fileName, FileMode.Open, FileAccess.Read))
            using (StreamReader reader = new StreamReader(fs, Encoding.UTF8))
                while ((line = reader.ReadLine()) != null)  // Bug1修复: 不跳过空行，读完全文
                {
                    lineInfos.Add(new LineInfo() { line = line, number = cnt++ });
                }
            lineInfos.Sort();
            return lineInfos;
        }

        [Description("修改单行内容,相同行号以最后出现的文本为准")]
        public static void UpdateSingle(List<LineInfo> updateLists, string fileName)
        {
            updateLists.Sort();
            if (updateLists.Count <= 0) return;
            int firstPtr = 0;
            string tempFile = fileName + ".tmp";  // Bug2修复: 不污染fileName
            List<LineInfo> lineInfos = GetLineInfos(fileName);

            using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new StreamWriter(fs, Encoding.UTF8))
            {
                for (int i = 0; i < lineInfos.Count; i++)
                {
                    if (firstPtr < updateLists.Count && updateLists[firstPtr].number == lineInfos[i].number)
                    {
                        // 跳过重复行号的旧值，只取最后一个
                        while (firstPtr + 1 < updateLists.Count && updateLists[firstPtr + 1].number == updateLists[firstPtr].number)
                        {
                            firstPtr++;
                        }
                        writer.WriteLine(updateLists[firstPtr].line);
                        firstPtr++;
                    }
                    else
                    {
                        writer.WriteLine(lineInfos[i].line);
                    }
                }
            }
            File.Delete(fileName);
            File.Move(tempFile, fileName);
        }

        [Description("添加注释和讲解")]
        public static void AddComment(List<LineInfo> linesList, string fileName)
        {
            linesList.Sort();
            if (linesList.Count <= 0) return;

            string tempFile = fileName + ".tmp";
            List<LineInfo> lineInfos = GetLineInfos(fileName);
            int ptr = 0;

            using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new StreamWriter(fs, Encoding.UTF8))
            {
                for (int i = 0; i < lineInfos.Count; i++)
                {
                    // 检查当前位置是否有注释要插入
                    if (ptr < linesList.Count && linesList[ptr].number == lineInfos[i].number)
                    {
                        // 写入所有目标为此行的注释
                        while (ptr < linesList.Count && linesList[ptr].number == lineInfos[i].number)
                        {
                            writer.WriteLine(linesList[ptr].line);
                            ptr++;
                        }
                        // 然后写入原始行
                        writer.WriteLine(lineInfos[i].line);
                    }
                    else
                    {
                        writer.WriteLine(lineInfos[i].line);
                    }
                }
                // 剩余注释追加到末尾
                while (ptr < linesList.Count)
                {
                    writer.WriteLine(linesList[ptr].line);
                    ptr++;
                }
            }
            File.Delete(fileName);
            File.Move(tempFile, fileName);
        }
    }
}
