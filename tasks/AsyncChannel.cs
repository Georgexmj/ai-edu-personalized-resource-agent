using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Channels;

namespace A3.tasks
{
    public record SimpleTask(string ID, object? args, string backMessage, Func<object?, Task> method);
    public class AsyncChannel
    {
        public static Channel<SimpleTask> channel = Channel.CreateBounded<SimpleTask>(3);
    }
}
