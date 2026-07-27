using System;
using System.Collections.Generic;
using System.Text;

namespace A3.rag
{
    public class WriteRag
    {
        public static async Task WriteToVector(string filePath,string studentId,
            int windowSize = 500,int leftleap = 50
            )
        {
            GenerateRag generateRag = await GenerateRag.CreateSync(studentId);
            string text = null;
            try
            {
                text = File.ReadAllText(filePath);
                if (string.IsNullOrEmpty(text)) throw new Exception($"{filePath} text is null!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{filePath}: {ex.Message}");
            }
            List<string> chunks = [];
            int start = 0;
            while (start < text!.Length)
            {
                int addLength = Math.Min(windowSize, text!.Length - start);
                string subStr = text!.Substring(start, addLength);
                chunks.Add(subStr);
                start += (windowSize - leftleap);
            }
            foreach(string substr in chunks)
            {
                await generateRag.Collection.UpsertAsync(new DocRag()
                {
                    key = Guid.NewGuid().ToString(),
                    Text = substr,
                    Directory = filePath.Substring(filePath.LastIndexOf('\\')),
                    readOnlyMemory = (await generateRag.Generator.GenerateAsync(
                            new[] { substr }
                        )).FirstOrDefault()?.Vector
                });
            }
        }
    }
}
