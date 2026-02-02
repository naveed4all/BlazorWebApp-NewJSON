using BlazorWebApp.Helpers;
using System.Text.Json;

namespace BlazorWebApp.Middlewares
{
    public class MessageHeaderMiddleware
    {
        private readonly RequestDelegate _next;

        public MessageHeaderMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Call the next middleware first
            await _next(context);

            // Add message header to response
            if (context.Items.TryGetValue("MessageHeader", out var header))
            {
                var messageHeader = header as MessageHeader;
                if (messageHeader != null)
                {
                    context.Response.Headers["X-Message-Id"] = messageHeader.MessageId;
                    context.Response.Headers["X-Message-Timestamp"] = messageHeader.MessageTimeStamp.ToString("o");
                    context.Response.Headers["X-Correlation-Id"] = messageHeader.CorrelationId;
                    context.Response.Headers["X-Total-Records"] = messageHeader.TotalRecords.ToString();
                    context.Response.Headers["X-Source"] = messageHeader.Source;
                    context.Response.Headers["X-Status"] = messageHeader.Status;

                    // Also add as JSON for complex clients
                    context.Response.Headers["X-Message-Header"] = JsonSerializer.Serialize(messageHeader);
                }
            }
        }
    }
}
