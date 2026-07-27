using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading.Channels;

namespace A3.middleware
{
    public class AsyncToolMess
    {
        // ===== 旧消息队列（保留兼容） =====
        private static Queue<string> messages = new Queue<string>();
        public static Queue<string> Messages { get { return messages; } }
        public static void SetMessage(string message) { messages.Enqueue(message); }
        public static string GetMessage() { return messages.Dequeue(); }

        // ===== 按学号存储待分屏预览的文件路径（SSE 未连接时的降级存储） =====
        private static readonly ConcurrentDictionary<string, List<string>> _pendingFiles = new();

        // ===== SSE 推送通道：每个学号一个 Channel =====
        private static readonly ConcurrentDictionary<string, (Channel<string> channel, int refCount)> _sseChannels = new();

        /// <summary>注册一个待通知的文件路径。SSE 连接时直接推送，否则存入降级列表。</summary>
        public static void AddPendingFile(string studentId, string filePath)
        {
            // SSE 推送优先
            if (_sseChannels.TryGetValue(studentId, out var entry))
            {
                if (entry.channel.Writer.TryWrite(filePath))
                    return;
                // TryWrite 失败（channel 已满或已完成），回退到降级列表
            }

            // 降级：存入列表（供 SSE 连接后首屏获取，或轮询兜底）
            _pendingFiles.AddOrUpdate(studentId,
                _ => new List<string> { filePath },
                (_, list) => { lock (list) { list.Add(filePath); } return list; });
        }

        /// <summary>订阅 SSE 推送，返回专属 Channel。调用方负责在 finally 中 Unsubscribe。</summary>
        public static Channel<string> Subscribe(string studentId)
        {
            var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
            {
                FullMode = BoundedChannelFullMode.DropOldest
            });

            _sseChannels.AddOrUpdate(studentId,
                _ => (channel, 1),
                (_, old) => (old.channel, old.refCount + 1));
            return channel;
        }

        /// <summary>取消订阅，refCount 归零时自动移除 channel</summary>
        public static void Unsubscribe(string studentId, Channel<string> channel)
        {
            if (_sseChannels.TryGetValue(studentId, out var entry) && entry.channel == channel)
            {
                int newCount = entry.refCount - 1;
                if (newCount <= 0)
                    _sseChannels.TryRemove(studentId, out _);
                else
                    _sseChannels[studentId] = (channel, newCount);
            }
            channel.Writer.TryComplete();
        }

        /// <summary>获取并清除降级列表中某学生的所有待处理文件（SSE 首屏用）</summary>
        public static string[] GetAndClearPendingFiles(string studentId)
        {
            if (_pendingFiles.TryRemove(studentId, out var list))
                return list.ToArray();
            return Array.Empty<string>();
        }
    }
}
