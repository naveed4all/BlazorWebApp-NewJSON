using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAuthJsonApp.Models;

namespace BlazorAuthJsonApp.Services
{
    public class HeaderDelegatingHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _accessor;
        private readonly IConfiguration _config;

        public HeaderDelegatingHandler(IHttpContextAccessor accessor, IConfiguration config)
        {
            _accessor = accessor;
            _config = config;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Inject MessageHeader
            var header = new MessageHeader
            {
                MessageId = "3fa85f64-5717-4562-b3fc-2c963f66afa6" ?? Guid.NewGuid().ToString(),
                CorrelationId = "3fa85f64-5717-4562-b3fc-2c963f66afa6" ?? Guid.NewGuid().ToString(),
                MessageTimeStamp = DateTime.UtcNow,
                //MessageId = Guid.NewGuid().ToString(),
                //MessageTimeStamp = DateTime.UtcNow,
                //Source = _config["MessageHeader:Source"] ?? "blazor-client"
            };
            request.Headers.Add("MessageHeader", JsonSerializer.Serialize(header));

            // Inject JWT if available
            if (_accessor.HttpContext?.Items.TryGetValue("JwtToken", out var tokenObj) == true && tokenObj is string token && !string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
