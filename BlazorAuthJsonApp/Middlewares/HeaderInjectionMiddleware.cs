using BlazorAuthJsonApp.Services.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace BlazorAuthJsonApp.Services
{
    public class HeaderInjectionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration _config;

        public HeaderInjectionMiddleware(RequestDelegate next, IConfiguration config)
        {
            _next = next;
            _config = config;
        }

        public async Task InvokeAsync(HttpContext context, IAuthenticationService authService)
        {
            // Store token in HttpContext.Items (memory-only, per-request)
            var token = authService.GetCurrentToken();
            if (!string.IsNullOrEmpty(token))
            {
                context.Items["JwtToken"] = token;
            }

            await _next(context);
        }
    }
}