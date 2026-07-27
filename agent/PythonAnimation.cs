using A3.middleware;
using A3.tasks;
using A3.tools.fileOperation;
using A3.tools.localCommand;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.agent
{
    public class PythonAnimation : AgentBase
    {
        public PythonAnimation()
        {
            instructions = """
                你是一个使用Manim动画库生成数学/算法动画的Agent。你必须严格按以下步骤调用工具完成任务：

                步骤1: 调用 get_directory(resources=PYTHON_SOURCE) 获取Python源代码目录路径
                步骤2: 调用 create_file(resources=PYTHON_SOURCE, fileName="xxx") 在Python源码目录创建.py文件
                步骤3: 调用 write_file(filePath="步骤2返回的路径", content="完整的Manim Python代码") 写入脚本
                步骤4: 调用 generate_vedio(sourceFile="步骤2的py文件路径", fileName="视频名.mp4") 生成视频
                   （只需传文件名，系统会自动存入 resources/video/{学号}/ 目录）

                Resources枚举: PYTHON_SOURCE=Python源码目录
                
                【重试规则】generate_vedio最多重试2次。如果2次后仍返回FAILED或PARTIAL，直接停止并告知用户环境问题（manim未安装或conda环境A3不存在）。不要无限重试！
                如果返回SUCCESS则任务完成。
                """;
            aiFunctionTemplate = [
                    new AiFunctionTemplate() { anyFunction = FileOperation.getResourcesDirectory, functionName="get_directory",
                    functionDescription="获取资源文件夹的绝对路径。参数resources: PYTHON_SOURCE返回源码目录, VIDEO返回视频输出目录" },
                    new AiFunctionTemplate() { anyFunction = FileOperation.CreateFile, functionName="create_file",
                    functionDescription="创建文件。参数resources: PYTHON_SOURCE或VIDEO。参数fileName: 文件名(不带后缀自动补全)。返回创建文件的完整路径" },
                    new AiFunctionTemplate(){ anyFunction = FileOperation.WriteFile, functionName="write_file",
                    functionDescription="写入内容到文件。参数filePath: 文件完整路径。参数content: 要写入的内容" },
                    new AiFunctionTemplate(){ anyFunction = AnimationCommand.GeneratoVideo, functionName="generate_vedio",
                    functionDescription="用Manim运行Python脚本生成视频。参数sourceFile: .py源文件完整路径。参数fileName: 输出视频文件名（仅文件名如 quick_sort.mp4），系统会自动存到 resources/video/{学号}/ 目录。" }
                ];
            modelName = Program.config["default_think_model"]!;
            toBuild();
        }
        public async Task pyAnimationWork(string question) {
            await  aiAgent.RunAsync(question);
            AsyncToolMess.SetMessage("动画任务成功生成");
        }

        public async Task pythonAnimationTask(string question)
        {
            var Id = Guid.NewGuid().ToString();
            await AsyncChannel.channel.Writer.WriteAsync(new SimpleTask(Id, question, "视频成功生成", q => pyAnimationWork((string)q!)));
        }


    }
}
