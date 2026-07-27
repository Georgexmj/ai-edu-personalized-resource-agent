using A3.agent;
using A3.Identify;
using A3.middleware;
using A3.rag;
using A3.tasks;
using Microsoft.Extensions.Configuration;
using System.Reflection;

namespace A3
{

    public class Program
    {
        public static readonly string EXE_DIR = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        public static readonly IConfiguration config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        public static readonly StudentIdentify currentStudent = Identify();

        public static string ReadPassword(string showBegin)
        {
            Console.Write(showBegin);
            string password = "";
            ConsoleKeyInfo key;
            do
            {
                key = Console.ReadKey(true);
               
                if(key.Key != ConsoleKey.Enter)
                {
                    if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                    {
                        Console.Write("\b \b");
                        password = password.Substring(0, password.Length - 1);
                        continue;
                    }
                        
                    password += key.KeyChar;
                    Console.Write("*");
                }

            } while (key.Key != ConsoleKey.Enter);
            return password;
        }

        private static StudentIdentify Identify()
        {
            Console.WriteLine("(Identify) >  please vertify your access by studentId");
            string studentId = "";
            while(string.IsNullOrEmpty(studentId)) 
            {
                studentId = ReadPassword("(user) [input \"exit\" to quit] >  ");
            }
            if (studentId == "exit")
            {
                Environment.Exit(1);
            }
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

        static async Task Main(string[] args)
        {

            Console.Clear();
            try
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
                ChatMain chatMain = new ChatMain();
                try
                {
                    await chatMain.preHandle();
                }catch(Exception ex)
                {
                    if(ex.Message != "exit start session")
                    {
                        Console.WriteLine(ex.Message);
                    }
                    return;
                }
                Console.WriteLine("=== Agent 已构建，开始发送请求 ===");
                await chatMain.workMainAgent();
                await chatMain.backHandle();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== 发生异常 ===\n{ex}");
            }

        }
    }
}
