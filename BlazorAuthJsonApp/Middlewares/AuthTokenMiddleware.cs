using BlazorAuthJsonApp.Services.Security;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace BlazorAuthJsonApp.Middleware
{
    public class AuthTokenMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AuthTokenMiddleware> _logger;
        private readonly ITokenService _tokenService;


        public AuthTokenMiddleware(RequestDelegate next, ILogger<AuthTokenMiddleware> logger, ITokenService tokenService)
        {
            _next = next;
            logger = logger;
            _tokenService = tokenService;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Validate token on each request
            var isValid = await _tokenService.IsTokenValidAsync();

            if (!isValid && !IsPublicEndpoint(context.Request.Path))
            {
                _logger.LogWarning("Invalid or expired token for request: {Path}", context.Request.Path);
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized - Token invalid or expired");
                return;
            }

            // Store token info in HttpContext for downstream use
            if (isValid)
            {
                var token = await _tokenService.GetTokenAsync();
                var sessionId = await _tokenService.GetSessionIdAsync();

                context.Items["AuthToken"] = token;
                context.Items["SessionId"] = sessionId;
                context.Items["IsAuthenticated"] = true;
                context.Items["TokenValidatedAt"] = DateTime.UtcNow;

                // Add security headers
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "DENY";
                context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
            }

            await _next(context);
        }

        private bool IsPublicEndpoint(PathString path)
        {
            var publicPaths = new[]
            {
                "/",
                "/login",
                "/api/auth/login",
                "/favicon.ico",
                "/_framework",
                "/_content",
                "/health",
                "/healthz",
                "/ready",
                "/css/",
                "/js/",
                "/images/"
            };

            return publicPaths.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));            
        }
    }
}

