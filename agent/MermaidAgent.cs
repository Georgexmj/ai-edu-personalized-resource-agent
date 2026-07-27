﻿﻿﻿﻿﻿using A3.middleware;
using A3.tasks;
using A3.tools.fileOperation;
using A3.tools.localCommand;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.agent
{
    public class MermaidAgent : AgentBase
    {
        public MermaidAgent()
        {
            instructions = """
                你是一个使用Mermaid生成思维导图/流程图的Agent。你必须严格按以下步骤调用工具完成任务：

                步骤1: 调用 get_resources_direction(resources=MERMAID_SOURCE) 获取Mermaid源码目录路径
                步骤2: 调用 create_file(resources=MERMAID_SOURCE, fileName="xxx") 在源码目录创建源文件，返回文件完整路径
                步骤3: 调用 write_file(filePath="步骤2返回的路径", content="完整的Mermaid代码") 写入Mermaid脚本
                步骤4: 调用 get_resources_direction(resources=MERMAID_GRAPH) 获取图片输出目录路径
                步骤5: 调用 generate_mermaid(mmdFile="步骤3的源文件路径", outputFile="输出图片名称.png") 渲染生成PNG图片

                Resources枚举: MERMAID_SOURCE=源码目录, MERMAID_GRAPH=图片输出目录

                【重要】不要跳过步骤1直接create_file！必须先获取目录路径，确认目录存在后再创建和写入文件。
                mermaid代码语法参考：
                - 思维导图用 mindmap 类型
                - 流程图用 graph TD 或 flowchart
                - 时序图用 sequenceDiagram
                - 类图用 classDiagram
                """;
            aiFunctionTemplate = [
                    new AiFunctionTemplate(){ anyFunction=MermaidOutput.GenerateMermaid,
                        functionDescription="渲染Mermaid源文件生成PNG图片。参数mmdFile: 源文件完整路径, outputFile: 输出PNG文件名",
                        functionName ="generate_mermaid"},
                    new AiFunctionTemplate(){ anyFunction=FileOperation.WriteFile,
                        functionDescription="写入内容到文件。参数filePath: 文件完整路径, content: 要写入的Mermaid代码",
                        functionName="write_file"},
                    new AiFunctionTemplate(){ anyFunction=FileOperation.CreateFile,
                        functionDescription="在指定资源目录创建文件。参数resources: MERMAID_SOURCE或MERMAID_GRAPH, fileName: 文件名。返回创建文件的完整路径",
                        functionName = "create_file"},
                    new AiFunctionTemplate(){ anyFunction=FileOperation.getResourcesDirectory,
                        functionDescription="获取资源目录的绝对路径。参数resources: MERMAID_SOURCE返回源码目录, MERMAID_GRAPH返回图片输出目录",
                        functionName="get_resources_direction"}
                ];
            toBuild();
        }

        public async Task MermaidAgentRun(string question)
        {
            await aiAgent.RunAsync(question);
            AsyncToolMess.SetMessage("mermaid图片成功生成");
        }

        public async Task AddMermaidTask(string question)
        {
            await AsyncChannel.channel.Writer.WriteAsync(new SimpleTask(Guid.NewGuid().ToString(), question,"思维导图成功生成", q => MermaidAgentRun((string)q!))); 
        }
    }
}
