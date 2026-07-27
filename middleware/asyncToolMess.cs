
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace A3.middleware
{
    public class AsyncToolMess
    {
        private static Queue<string> messages = new Queue<string>();
        public static Queue<string> Messages { get { return messages; } }
        public static void SetMessage(string message)
        {
            messages.Enqueue(message);
        }
        public static string GetMessage()
        {
            return messages.Dequeue();
        }
    }
}
