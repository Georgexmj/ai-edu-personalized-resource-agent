using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.middleware
{
     
    public class Middleware
    {
        public static async ValueTask<Object?> generalMiddleware(
                AIAgent aIAgent,
                FunctionInvocationContext functionInvocationContext,
                Func<FunctionInvocationContext, CancellationToken, ValueTask<Object?>> func,
                CancellationToken cancellationToken
            )
        {
            Console.WriteLine($"[中间件] 正在调用: {functionInvocationContext.CallContent.Name}");
            foreach(var arg in functionInvocationContext.Arguments)
            {
                Console.WriteLine($"  参数: {arg.Key} = {arg.Value}");
            }
            try
            {
                var result = await func.Invoke(functionInvocationContext, cancellationToken);
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[中间件] 调用 {functionInvocationContext.CallContent.Name} 失败: {ex.Message}");
                return $"调用失败: {ex.Message}";
            }
        }
    }
}
