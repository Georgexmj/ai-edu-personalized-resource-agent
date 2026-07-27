using Microsoft.Extensions.VectorData;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.rag
{
    public class DocRag
    {
        [VectorStoreKey]
        public string key { get; set; }
        [VectorStoreData]
        public string Text { get; set; }
        [VectorStoreData]
        public string Directory { get; set; }
        [VectorStoreVector(1024)]
        public ReadOnlyMemory<float>? readOnlyMemory { get; set; }

    }
}
