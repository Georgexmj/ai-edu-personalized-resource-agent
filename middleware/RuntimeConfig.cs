namespace A3.middleware;

/// <summary>
/// 运行时配置存储 — 替代配置文件，由前端页面设置 API Key
/// </summary>
public static class RuntimeConfig
{
    private static readonly object _lock = new();

    private static string? _apiKey;
    private static string? _endpoint;
    
    /// <summary>默认端点</summary>
    public const string DefaultEndpoint = "https://api.deepseek.com/v1";
    
    /// <summary>所有 Agent 统一使用的模型</summary>
    public const string ModelName = "deepseek-v4-pro";

    /// <summary>是否已配置 API Key</summary>
    public static bool IsConfigured
    {
        get { lock (_lock) return !string.IsNullOrWhiteSpace(_apiKey); }
    }

    /// <summary>API Key</summary>
    public static string ApiKey
    {
        get { lock (_lock) return _apiKey ?? ""; }
        set { lock (_lock) { _apiKey = value; } }
    }

    /// <summary>API Endpoint</summary>
    public static string Endpoint
    {
        get { lock (_lock) return string.IsNullOrWhiteSpace(_endpoint) ? DefaultEndpoint : _endpoint; }
        set { lock (_lock) { _endpoint = value; } }
    }
}
