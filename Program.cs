using A3.agent;
using A3.Identify;
using A3.middleware;
using A3.tasks;
using A3.tools.fileOperation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.ClientModel;
using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OpenAI;
using OpenAI.Chat;

namespace A3
{
    public class A3Agent
    {
        public static readonly string EXE_DIR = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        public static readonly IConfiguration config = new ConfigurationBuilder().AddUserSecrets<A3Agent>().Build();

        // ===== Token 存储：token -> (studentId, expiry) =====
        private static readonly ConcurrentDictionary<string, (string studentId, DateTime expiry)> _tokens = new();
        private static readonly TimeSpan TokenExpiry = TimeSpan.FromHours(6);

        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));
            var app = builder.Build();
            app.UseCors();

            // 启动后台异步任务消费者
            _ = Task.Run(ListenAsyncChannel);

            // ===== 中间件：Token 鉴权 =====
            app.Use(async (context, next) =>
            {
                // 跳过登录 & 健康检查 & SSE & 配置（SSE 通过 query token 自行鉴权）
                if (context.Request.Path.StartsWithSegments("/api/auth/login") ||
                    context.Request.Path.StartsWithSegments("/api/health") ||
                    context.Request.Path.StartsWithSegments("/api/config") ||
                    context.Request.Path.StartsWithSegments("/api/chat/file-stream"))
                {
                    await next();
                    return;
                }

                var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
                if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 401;
                    await context.Response.WriteAsJsonAsync(new { error = "未提供认证令牌，请先调用 /api/auth/login" });
                    return;
                }

                var token = authHeader["Bearer ".Length..].Trim();
                if (!_tokens.TryGetValue(token, out var entry) || entry.expiry < DateTime.UtcNow)
                {
                    _tokens.TryRemove(token, out _);
                    context.Response.StatusCode = 401;
                    await context.Response.WriteAsJsonAsync(new { error = "令牌无效或已过期，请重新登录" });
                    return;
                }

                context.Items["StudentId"] = entry.studentId;
                context.Items["Token"] = token;
                await next();
            });

            // ===== API 路由 =====

            // 健康检查
            app.MapGet("/api/health", () => Results.Ok(new
            {
                status = "ok",
                activeChatSessions = ChatSessionManager.ActiveSessionCount,
                time = DateTime.Now
            }));

            // ===== 运行时配置（API Key 网页配置） =====
            app.MapGet("/api/config/status", () =>
            {
                return Results.Ok(new
                {
                    configured = RuntimeConfig.IsConfigured,
                    modelName = RuntimeConfig.ModelName,
                });
            });

            app.MapPost("/api/config/set", async (HttpContext context, ConfigSetRequest req) =>
            {
                if (string.IsNullOrWhiteSpace(req.ApiKey))
                    return Results.BadRequest(new { error = "API Key 不能为空" });

                var endpoint = string.IsNullOrWhiteSpace(req.Endpoint)
                    ? RuntimeConfig.DefaultEndpoint
                    : req.Endpoint;

                // 用 deepseek-v4-flash 发送一条简单请求来验证 API Key
                try
                {
                    var testClient = new OpenAIClient(
                        new ApiKeyCredential(req.ApiKey),
                        new OpenAIClientOptions { Endpoint = new Uri(endpoint) }
                    ).GetChatClient("deepseek-v4-flash");

                    var testResult = await testClient.CompleteChatAsync("hi");
                    var reply = testResult.Value.Content.FirstOrDefault()?.Text ?? "";

                    if (string.IsNullOrWhiteSpace(reply))
                        return Results.BadRequest(new { error = "API Key 无效：DeepSeek 返回空响应" });

                    Console.WriteLine($"[Config] DeepSeek 验证通过: \"{reply}\"");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Config] DeepSeek 验证失败: {ex.Message}");
                    return Results.BadRequest(new { error = $"API Key 验证失败：{ex.Message}" });
                }

                // 验证通过，保存配置
                RuntimeConfig.ApiKey = req.ApiKey;
                if (!string.IsNullOrWhiteSpace(req.Endpoint))
                    RuntimeConfig.Endpoint = req.Endpoint;

                Console.WriteLine($"[Config] API Key 已保存 (endpoint: {RuntimeConfig.Endpoint})");
                return Results.Ok(new { message = "配置成功，API 验证通过", modelName = RuntimeConfig.ModelName });
            });

            // ===== 文件下载（自动触发浏览器下载） =====
            app.MapGet("/api/files/download", (HttpContext context, string path) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;

                if (string.IsNullOrWhiteSpace(path))
                    return Results.BadRequest(new { error = "缺少 path 参数" });

                if (!FileOperation.IsPathInStudentDir(path, studentId))
                    return Results.Json(new { error = "无权访问该文件或路径不合法" }, statusCode: 403);

                if (!File.Exists(path))
                    return Results.NotFound(new { error = $"文件不存在: {Path.GetFileName(path)}" });

                var fileName = Path.GetFileName(path);
                var contentType = FileOperation.GetContentType(fileName);

                // Content-Disposition: attachment 触发浏览器下载
                return Results.File(path, contentType, fileName);
            });

            // 登录认证
            app.MapPost("/api/auth/login", (LoginRequest req) =>
            {
                if (string.IsNullOrWhiteSpace(req.StudentId))
                    return Results.BadRequest(new { error = "学号不能为空" });

                try
                {
                    var student = IdentifyStudent.FoundStudent(req.StudentId);
                    var token = GenerateToken(req.StudentId);
                    _tokens[token] = (req.StudentId, DateTime.UtcNow.Add(TokenExpiry));

                    return Results.Ok(new
                    {
                        token,
                        studentId = student.studentId,
                        studentName = student.studentName,
                        expiresIn = TokenExpiry.TotalSeconds
                    });
                }
                catch (IdentifyException ex)
                {
                    return Results.Json(new { error = ex.errMsg }, statusCode: 401);
                }
            });

            // 退出登录
            app.MapPost("/api/auth/logout", (HttpContext context) =>
            {
                var token = context.Items["Token"]?.ToString();
                if (token != null)
                    _tokens.TryRemove(token, out _);

                return Results.Ok(new { message = "已登出" });
            });

            // ===== Chat 接口 =====

            // 查询历史会话列表
            app.MapGet("/api/chat/history", (HttpContext context) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;
                var history = ChatMain.ListHistorySessions(studentId);

                return Results.Ok(new
                {
                    studentId,
                    total = history.Count,
                    sessions = history.Select(h => new
                    {
                        fileName = h.fileName,
                        summary = h.summary,
                        dateTime = h.dateTime.ToString("yyyy-MM-dd HH:mm:ss")
                    })
                });
            });

            // 开始聊天（支持从历史恢复）
            app.MapPost("/api/chat/start", async (HttpContext context, ChatStartRequest req) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;

                string sessionKey;
                string welcomeMessage;

                if (!string.IsNullOrWhiteSpace(req.HistoryFileName))
                {
                    try
                    {
                        (sessionKey, welcomeMessage) = await ChatSessionManager.StartSessionFromHistory(
                            studentId, req.HistoryFileName);
                    }
                    catch (FileNotFoundException)
                    {
                        return Results.NotFound(new { error = $"历史会话文件 {req.HistoryFileName} 不存在" });
                    }
                }
                else
                {
                    (sessionKey, welcomeMessage) = await ChatSessionManager.StartSession(studentId);
                }

                return Results.Ok(new
                {
                    chatSessionId = sessionKey,
                    message = welcomeMessage
                });
            });

            // 发送消息
            app.MapPost("/api/chat/message", async (HttpContext context, ChatMessageRequest req) =>
            {
                if (string.IsNullOrWhiteSpace(req.ChatSessionId))
                    return Results.BadRequest(new { error = "chatSessionId 不能为空" });
                if (string.IsNullOrWhiteSpace(req.Message))
                    return Results.BadRequest(new { error = "消息不能为空" });

                var (response, files) = await ChatSessionManager.ProcessMessage(req.ChatSessionId, req.Message);
                if (response == null)
                    return Results.NotFound(new { error = $"会话 {req.ChatSessionId} 不存在或已过期" });

                return Results.Ok(new
                {
                    chatSessionId = req.ChatSessionId,
                    response,
                    files = files ?? Array.Empty<string>()
                });
            });

            // 结束聊天
            app.MapPost("/api/chat/end", async (HttpContext context, ChatEndRequest req) =>
            {
                if (string.IsNullOrWhiteSpace(req.ChatSessionId))
                    return Results.BadRequest(new { error = "chatSessionId 不能为空" });

                bool success = await ChatSessionManager.EndSession(req.ChatSessionId);
                if (!success)
                    return Results.NotFound(new { error = $"会话 {req.ChatSessionId} 不存在" });

                return Results.Ok(new { message = "会话已结束并保存" });
            });

            // ===== 考试文件上传（学生提交作答后的试卷） =====

            app.MapPost("/api/exam/upload", async (HttpContext context, IFormFile file) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;

                if (file == null || file.Length == 0)
                    return Results.BadRequest(new { error = "请选择一个文件上传" });

                // 只允许 .md / .txt / .json 文本类文件
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (ext != ".md" && ext != ".txt" && ext != ".json")
                    return Results.BadRequest(new { error = "仅支持 .md / .txt / .json 文件" });

                // 保存到 resources/exam/{学号}/ 目录
                var examDir = FileOperation.getResourcesDirectory("EXAM");
                var studentExamDir = Path.Combine(examDir, studentId);
                Directory.CreateDirectory(studentExamDir);

                var savePath = Path.Combine(studentExamDir, file.FileName);

                using (var stream = new FileStream(savePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var downloadUrl = $"/api/files/download?path={Uri.EscapeDataString(savePath)}";

                return Results.Ok(new
                {
                    message = $"文件 {file.FileName} 已提交成功",
                    fileName = file.FileName,
                    filePath = savePath,
                    downloadUrl,
                    hint = "文件已上传，您可以在对话中说\"批改 " + file.FileName + "\"来进行批改"
                });
            }).DisableAntiforgery();  // 开发阶段关闭反伪造，生产环境建议开启

            // ===== 学生画像接口 =====

            // 启动画像构建
            app.MapPost("/api/image/start", async (HttpContext context, ImageStartRequest req) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;
                var (sessionId, question) = await ImageSessionManager.StartSession(
                    studentId, req.Name ?? "学生");

                return Results.Ok(new
                {
                    imageSessionId = sessionId,
                    question,
                    questionIndex = 0,
                    totalQuestions = 10
                });
            });

            // 回答画像问题
            app.MapPost("/api/image/answer", async (HttpContext context, ImageAnswerRequest req) =>
            {
                if (string.IsNullOrWhiteSpace(req.ImageSessionId))
                    return Results.BadRequest(new { error = "imageSessionId 不能为空" });

                try
                {
                    var (nextQuestion, finalResult) = await ImageSessionManager.AnswerQuestion(
                        req.ImageSessionId, req.Answer ?? "");

                    if (finalResult != null)
                    {
                        return Results.Ok(new
                        {
                            done = true,
                            imageSessionId = req.ImageSessionId,
                            result = finalResult
                        });
                    }

                    var (qIdx, total) = ImageSessionManager.GetProgress(req.ImageSessionId);
                    return Results.Ok(new
                    {
                        done = false,
                        imageSessionId = req.ImageSessionId,
                        question = nextQuestion,
                        questionIndex = qIdx + 1,
                        totalQuestions = total
                    });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.NotFound(new { error = ex.Message });
                }
            });

            // 保存画像结果到 JSON 文件
            app.MapPost("/api/image/save", (HttpContext context, ImageSaveRequest req) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;
                var imageDir = FileOperation.getResourcesDirectory("STUDENT_IMAGE");
                var studentImageDir = Path.Combine(imageDir, studentId);
                Directory.CreateDirectory(studentImageDir);

                var savePath = Path.Combine(studentImageDir, "profile_result.json");
                File.WriteAllText(savePath, JsonSerializer.Serialize(req, new JsonSerializerOptions { WriteIndented = true }));

                return Results.Ok(new { message = "画像已保存", path = savePath });
            });

            // 加载画像结果
            app.MapGet("/api/image/load", (HttpContext context) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;
                var imageDir = FileOperation.getResourcesDirectory("STUDENT_IMAGE");
                var studentImageDir = Path.Combine(imageDir, studentId);
                var loadPath = Path.Combine(studentImageDir, "profile_result.json");

                if (!File.Exists(loadPath))
                    return Results.NotFound(new { error = "尚未构建画像" });

                var json = File.ReadAllText(loadPath);
                return Results.Ok(JsonSerializer.Deserialize<object>(json));
            });

            // ===== 分屏预览：轮询端点（SSE 兜底方案） =====
            app.MapGet("/api/chat/pending-files", (HttpContext context, string chatSessionId) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;

                if (string.IsNullOrWhiteSpace(chatSessionId) || !ChatSessionManager.SessionExists(chatSessionId))
                    return Results.Ok(new { files = Array.Empty<string>() });

                var files = new List<string>();
                files.AddRange(AsyncToolMess.GetAndClearPendingFiles(studentId));

                // 磁盘补救：仅返回当前会话创建后生成的文件
                var sessionCreatedAt = ChatSessionManager.GetSessionCreatedAt(chatSessionId);
                if (sessionCreatedAt.HasValue)
                {
                    string[] scanDirs = [
                        Path.Combine(A3Agent.EXE_DIR, "media", "videos"),
                        FileOperation.getResourcesDirectory("MERMAID_GRAPH"),
                        FileOperation.getResourcesDirectory("STUDENT_IMAGE"),
                    ];

                foreach (var baseDir in scanDirs)
                {
                    if (!Directory.Exists(baseDir)) continue;
                    try
                    {
                        var mediaFiles = Directory.GetFiles(baseDir, "*.*", SearchOption.AllDirectories)
                            .Where(f =>
                            {
                                var ext = Path.GetExtension(f).ToLowerInvariant();
                                if (ext != ".mp4" && ext != ".webm" && ext != ".png" && ext != ".jpg" && ext != ".jpeg")
                                    return false;
                                // 只返回当前会话创建后的文件
                                var lastWrite = File.GetLastWriteTime(f);
                                if (lastWrite < sessionCreatedAt.Value) return false;
                                // 确保文件在学生的子目录中
                                var relativePath = Path.GetRelativePath(baseDir, f);
                                return relativePath.StartsWith(studentId + Path.DirectorySeparatorChar) ||
                                       relativePath.StartsWith(studentId + Path.AltDirectorySeparatorChar);
                            })
                            .Select(f => Path.GetFullPath(f));

                        foreach (var f in mediaFiles)
                        {
                            if (!files.Contains(f))
                                files.Add(f);
                        }
                    }
                    catch { /* 目录扫描失败静默跳过 */ }
                }
                } // if (sessionCreatedAt.HasValue)

                if (files.Count > 0)
                    Console.WriteLine($"[Polling] 返回 {files.Count} 个文件给 studentId={studentId}");

                return Results.Ok(new { files = files.ToArray() });
            });

            // ===== SSE：聊天消息流式输出 =====
            app.MapPost("/api/chat/message-stream", async (HttpContext context, ChatMessageRequest req) =>
            {
                var studentId = context.Items["StudentId"]?.ToString()!;

                if (string.IsNullOrWhiteSpace(req.ChatSessionId))
                {
                    context.Response.StatusCode = 400;
                    await context.Response.WriteAsJsonAsync(new { error = "chatSessionId 不能为空" });
                    return;
                }
                if (string.IsNullOrWhiteSpace(req.Message))
                {
                    context.Response.StatusCode = 400;
                    await context.Response.WriteAsJsonAsync(new { error = "消息不能为空" });
                    return;
                }

                // 设置 SSE 响应头
                context.Response.Headers.Append("Content-Type", "text/event-stream");
                context.Response.Headers.Append("Cache-Control", "no-cache");
                context.Response.Headers.Append("Connection", "keep-alive");
                await context.Response.Body.FlushAsync();

                // 获取 ChatMain 会话
                var (chatMain, _) = ChatSessionManager.GetSessionState(req.ChatSessionId);
                if (chatMain == null)
                {
                    await context.Response.WriteAsync($"data: {JsonSerializer.Serialize(new { error = "会话不存在" })}\n\n");
                    await context.Response.Body.FlushAsync();
                    return;
                }

                // 创建 token Channel
                var tokenChannel = System.Threading.Channels.Channel.CreateUnbounded<string>();

                // 启动流式处理（异步，不阻塞）
                var processTask = chatMain.ProcessMessageStreamAsync(req.Message, tokenChannel);

                // 从 Channel 读取并推送 SSE 事件
                try
                {
                    await foreach (var token in tokenChannel.Reader.ReadAllAsync(context.RequestAborted))
                    {
                        string json;
                        if (token.StartsWith("__DONE__:"))
                        {
                            // 完成信号：包含文件列表
                            var filesStr = token["__DONE__:".Length..];
                            var files = string.IsNullOrEmpty(filesStr)
                                ? Array.Empty<string>()
                                : filesStr.Split('|', StringSplitOptions.RemoveEmptyEntries);
                            json = JsonSerializer.Serialize(new { done = true, files });
                        }
                        else
                        {
                            // 普通文本 token
                            json = JsonSerializer.Serialize(new { token });
                        }

                        await context.Response.WriteAsync($"data: {json}\n\n");
                        await context.Response.Body.FlushAsync();
                    }
                }
                catch (OperationCanceledException)
                {
                    // 客户端断开
                }

                await processTask; // 确保后台任务完成
            });

            // ===== SSE：异步任务完成后主动推送文件到前端 =====
            app.MapGet("/api/chat/file-stream", async (HttpContext context, string chatSessionId, string token) =>
            {
                // SSE 自行鉴权（绕过全局中间件，通过 query 参数传 token）
                if (string.IsNullOrWhiteSpace(token) || !_tokens.TryGetValue(token, out var entry) || entry.expiry < DateTime.UtcNow)
                {
                    context.Response.StatusCode = 401;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new { error = "未授权：token 无效或已过期" });
                    return;
                }
                var studentId = entry.studentId;

                if (string.IsNullOrWhiteSpace(chatSessionId) || !ChatSessionManager.SessionExists(chatSessionId))
                {
                    context.Response.StatusCode = 404;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new { error = $"会话 {chatSessionId} 不存在" });
                    return;
                }

                context.Response.Headers.Append("Content-Type", "text/event-stream");
                context.Response.Headers.Append("Cache-Control", "no-cache");
                context.Response.Headers.Append("Connection", "keep-alive");
                await context.Response.Body.FlushAsync();  // 立即发送 headers，否则浏览器 fetch 永远不会 resolve

                var channel = AsyncToolMess.Subscribe(studentId);

                try
                {
                    // 首屏：发送 SSE 连接未建立期间的降级文件
                    var pendingFiles = AsyncToolMess.GetAndClearPendingFiles(studentId);
                    foreach (var file in pendingFiles)
                    {
                        var json = JsonSerializer.Serialize(new { file });
                        await context.Response.WriteAsync($"data: {json}\n\n");
                        await context.Response.Body.FlushAsync();
                    }

                    // 持续推送后续到达的文件
                    await foreach (var filePath in channel.Reader.ReadAllAsync(context.RequestAborted))
                    {
                        var json = JsonSerializer.Serialize(new { file = filePath });
                        await context.Response.WriteAsync($"data: {json}\n\n");
                        await context.Response.Body.FlushAsync();
                    }
                }
                catch (OperationCanceledException)
                {
                    // 客户端断开连接，正常
                }
                finally
                {
                    AsyncToolMess.Unsubscribe(studentId, channel);
                }
            });

            // ===== 启动 =====
            Console.WriteLine("=== A3 Web API 启动 ===");
            Console.WriteLine("端点:");

            app.Run("https://localhost:3000");
        }

        // ===== 后台任务消费者 =====
        private static async Task ListenAsyncChannel()
        {
            Console.WriteLine("[AsyncChannel] 后台消费者已启动，等待任务...");
            await foreach (var obj in AsyncChannel.channel.Reader.ReadAllAsync())
            {
                Console.WriteLine($"[AsyncChannel] 收到任务: {obj.backMessage} (ID: {obj.ID})");
                _ = Task.Run(async () =>
                {
                    try
                    {
                        Console.WriteLine($"[AsyncChannel] 开始执行任务: {obj.ID}");
                        await obj.method(obj.args);
                        Console.WriteLine($"[系统] {obj.backMessage} (任务ID: {obj.ID})");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[系统] 任务失败: {ex.Message}\n{ex.StackTrace}");
                    }
                });
            }
        }

        // ===== Token 生成 =====
        private static string GenerateToken(string studentId)
        {
            var randomBytes = RandomNumberGenerator.GetBytes(32);
            var payload = $"{studentId}:{DateTime.UtcNow.Ticks}:{Convert.ToBase64String(randomBytes)}";
            var hash = HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(config["auth:secret"] ?? "A3-DEFAULT-SECRET-KEY-CHANGE-ME"),
                Encoding.UTF8.GetBytes(payload));
            return Convert.ToBase64String(hash).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }
    }

    // ===== 请求 DTO =====

    public record LoginRequest(string StudentId);

    public record ConfigSetRequest(string ApiKey, string? Endpoint);

    public record ChatStartRequest(string? HistoryFileName);

    public record ChatMessageRequest(string ChatSessionId, string Message);

    public record ChatEndRequest(string ChatSessionId);

    public record ImageStartRequest(string? Name);

    public record ImageAnswerRequest(string ImageSessionId, string? Answer);

    public record ImageSaveRequest(
        string StudentName,
        int TotalQuestions,
        List<ImageQuestionItem> Questions,
        List<string> Answers,
        string Result
    );

    public record ImageQuestionItem(string Question, string[] Options);
}
