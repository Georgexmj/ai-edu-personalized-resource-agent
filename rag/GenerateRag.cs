using ElBruno.LocalEmbeddings;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel.Connectors.SqliteVec;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.rag
{
    public class GenerateRag
    {
        private IEmbeddingGenerator<string, Embedding<float>> _generator;
        private SqliteCollection<string, DocRag> _collections;
        public IEmbeddingGenerator<string, Embedding<float>> Generator { get => _generator;}
        public SqliteCollection<string, DocRag> Collection { get => _collections; }

        private GenerateRag() { }
        public static async Task<GenerateRag> CreateSync(string studentId){
            GenerateRag generateRag = new GenerateRag();
            generateRag._generator = new LocalEmbeddingGenerator(new ElBruno.LocalEmbeddings.Options.LocalEmbeddingsOptions()
            {
                ModelName = "bge-large-zh-v1.5",
                ModelPath = Path.Combine(Program.EXE_DIR,@"../../../resources/bge-large-zh-v1.5")
            });
            generateRag._collections = new SqliteCollection<string, DocRag>(
                    "Data Source=rag_A3.db",
                    $"student_{studentId}",
                    new SqliteCollectionOptions()
                    {
                        EmbeddingGenerator = generateRag._generator
                    }
                );
            await generateRag._collections.EnsureCollectionExistsAsync();
            return generateRag;
        }
    }
}
