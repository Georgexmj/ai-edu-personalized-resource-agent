using System;
using System.Collections.Generic;
using System.Text;

namespace A3.rag
{
    public class ReadRag
    {
        public static async Task<List<string>> ReadFromVector(string studentId,string question)
        {
            GenerateRag generate = await GenerateRag.CreateSync(studentId);
            List < String > strings= [];
            await foreach(var response in generate.Collection.SearchAsync(question, top: 3))
            {
                strings.Add(response.Record.Text);
            }
            return strings;
        }
    }
}
