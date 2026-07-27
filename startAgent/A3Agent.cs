using A3.agent;
using A3.Identify;
using A3.middleware;
using A3.rag;
using A3.tasks;
using Microsoft.Extensions.Configuration;
using System.Reflection;

namespace A3
{

    public class AgentFrameStart
    {
       
       

        private static StudentIdentify Identify(string studentId)
        {
            StudentIdentify? studentIdentify = null;
            try
            {
                studentIdentify = IdentifyStudent.FoundStudent(studentId);
                return studentIdentify;
            }catch(IdentifyException ex)
            {
                Console.WriteLine(ex.errMsg);
                Environment.Exit(1);
            }
            Console.WriteLine("--------------------校验成功------------------------");
            return studentIdentify;
        }

        private async Task listenTask()
        {
            _ = Task.Run(async () =>
            {
                await foreach (var obj in AsyncChannel.channel.Reader.ReadAllAsync())
                {
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await obj.method(obj.args);
                            Console.WriteLine($"\n[系统] {obj.backMessage} (任务ID: {obj.ID})");
                            Console.Write("(User) > ");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"\n[系统] 任务失败: {ex.Message}");
                            Console.Write("(User) > ");
                        }
                    });
                }
            });
        }

        private async Task<ChatMain> InitChat(string studentId)
        {
            ChatMain chatMain = new ChatMain(studentId);
            try
            {
                await chatMain.preHandle();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            return chatMain;
        }

        private async Task QuitChat(ChatMain chatMain)
        {
            try
            {
                await chatMain.backHandle();

            }catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
