namespace OllamaChat.Middleware
{
    public class RateLimitMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RateLimitMiddleware> _logger;
        private readonly Dictionary<string, (int Count, DateTime ResetTime)> _requestCounts = new();
        private readonly int _maxRequests = 10;
        private readonly int _timeWindowSeconds = 60;
        private readonly object _lock = new object();

        public RateLimitMiddleware(RequestDelegate next, ILogger<RateLimitMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var clientId = context.Request.Headers["Authorization"].ToString()
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown";

            lock (_lock)
            {
                if (_requestCounts.TryGetValue(clientId, out var value))
                {
                    var (count, resetTime) = value;
                    if (DateTime.UtcNow > resetTime)
                    {
                        _requestCounts[clientId] = (1, DateTime.UtcNow.AddSeconds(_timeWindowSeconds));
                    }
                    else if (count >= _maxRequests)
                    {
                        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                        _logger.LogWarning($"Rate limit exceeded for {clientId}");
                        context.Response.ContentType = "application/json";
                        return;
                    }
                    else
                    {
                        _requestCounts[clientId] = (count + 1, resetTime);
                    }
                }
                else
                {
                    _requestCounts[clientId] = (1, DateTime.UtcNow.AddSeconds(_timeWindowSeconds));
                }
            }

            await _next(context);
        }
    }
}