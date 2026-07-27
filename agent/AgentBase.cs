using A3;
using Google.Protobuf.WellKnownTypes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;
using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Text;

namespace A3.agent
{

    using MiddlewareFunction = Func<
            AIAgent,
            FunctionInvocationContext,
            Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>>,
            CancellationToken,
            ValueTask<object?>
            >;

    //public delegate ValueTask<object?> MiddleWare(
    //            AIAgent aIAgent,
    //            FunctionInvocationContext functionInvocationContext,
    //            Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> func,
    //            CancellationToken cancellationToken
    //        );


    public class AiFunctionTemplate
    {
        public required Delegate anyFunction { get; set; }
        public required string functionName { get; set; }
        public required string functionDescription { get; set; }

    }
    public class AgentBase
    {

        private string _api_key = Program.config["defaultAgent_api_key"]!;
        private string _end_point = Program.config["defaultAgent_endPoint"]!;
        private string _model_name = Program.config["default_fast_model"]!;
        private string _instructions = "you is a helpful agent assistant";
        private List<AiFunctionTemplate> _ai_function_template = new List<AiFunctionTemplate>();

        protected bool onJson
        {
            get; set;
        }

        protected string apiKey
        {
            get => _api_key;
            set => _api_key = value ?? _api_key;
        }

        protected MiddlewareFunction middleware
        {
            set; get;
        }

        protected string modelName
        {
            get => _model_name;
            set => _model_name = value ?? _model_name;
        }
        protected string endPoint
        {
            get => _end_point;
            set => _end_point = value ?? _api_key;
        }

        protected string instructions
        {
            get => _instructions;
            set => _instructions = value ?? _instructions;
        }

        protected List<AiFunctionTemplate> aiFunctionTemplate { get => _ai_function_template; set => _ai_function_template = value; }

        protected void toBuild()
        {
            List<AITool> aITools = aiFunctionTemplate.Select(
                    x => AIFunctionFactory.Create(x.anyFunction, x.functionName, x.functionDescription)
                ).Cast<AITool>().ToList();
            Console.WriteLine($"[AgentBase] 注册了 {aITools.Count} 个工具:");
            foreach (var tool in aITools)
            {
                Console.WriteLine($"  - {tool.Name}");
            }
            _ai_agent = new OpenAIClient(
                    new ApiKeyCredential(_api_key),
                    new OpenAIClientOptions()
                    {
                        Endpoint = new Uri(_end_point)
                    }
                ).GetChatClient(_model_name).AsIChatClient().AsAIAgent(
                    instructions: _instructions,
                    tools: aITools

                );
            if (middleware != null) { _ai_agent = _ai_agent.AsBuilder().Use(middleware).Build(); }
        }

        private AIAgent _ai_agent;
        public AIAgent aiAgent { get { return _ai_agent; } }

        public virtual string WorkBase() { return ""; }
        public virtual async Task<string> WorkBaseSync() { return ""; }

    }

}
