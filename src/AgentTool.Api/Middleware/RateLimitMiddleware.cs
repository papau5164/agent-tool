using System.Collections.Concurrent;

namespace AgentTool.Api.Middleware;

/// <summary>
/// Middleware for rate limiting requests
/// </summary>
public class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitMiddleware> _logger;
    private readonly ConcurrentDictionary<string, RateLimitEntry> _clients = new();
    private readonly RateLimitOptions _options;

    public RateLimitMiddleware(
        RequestDelegate next,
        ILogger<RateLimitMiddleware> logger,
        RateLimitOptions options)
    {
        _next = next;
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientId = GetClientId(context);
        var entry = _clients.GetOrAdd(clientId, _ => new RateLimitEntry());

        // Clean up old entries
        entry.Cleanup(_options.Window);

        // Check rate limit
        if (entry.RequestCount >= _options.MaxRequests)
        {
            _logger.LogWarning(
                "Rate limit exceeded for client {ClientId} ({RequestCount}/{MaxRequests})",
                clientId,
                entry.RequestCount,
                _options.MaxRequests);

            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = _options.Window.TotalSeconds.ToString();
            
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Rate limit exceeded",
                retryAfter = _options.Window.TotalSeconds
            });
            
            return;
        }

        // Record request
        entry.RecordRequest();

        // Add rate limit headers
        context.Response.Headers["X-RateLimit-Limit"] = _options.MaxRequests.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = 
            (_options.MaxRequests - entry.RequestCount).ToString();
        context.Response.Headers["X-RateLimit-Reset"] = 
            new DateTimeOffset(entry.WindowStart.Add(_options.Window)).ToUnixTimeSeconds().ToString();

        await _next(context);
    }

    private string GetClientId(HttpContext context)
    {
        // Use user ID if authenticated, otherwise use IP address
        var userId = context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        
        if (!string.IsNullOrEmpty(userId))
            return $"user:{userId}";

        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"ip:{ip}";
    }

    private class RateLimitEntry
    {
        private readonly List<DateTime> _requests = new();
        public DateTime WindowStart { get; private set; } = DateTime.UtcNow;

        public int RequestCount => _requests.Count;

        public void RecordRequest()
        {
            _requests.Add(DateTime.UtcNow);
        }

        public void Cleanup(TimeSpan window)
        {
            var cutoff = DateTime.UtcNow - window;
            _requests.RemoveAll(r => r < cutoff);

            if (_requests.Count == 0)
                WindowStart = DateTime.UtcNow;
        }
    }
}

/// <summary>
/// Rate limit configuration options
/// </summary>
public class RateLimitOptions
{
    /// <summary>
    /// Maximum requests per window
    /// </summary>
    public int MaxRequests { get; set; } = 100;

    /// <summary>
    /// Time window for rate limiting
    /// </summary>
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
}
