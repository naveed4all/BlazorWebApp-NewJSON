using BlazorAuthJsonApp.Models;
using BlazorAuthJsonApp.Services.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BlazorAuthJsonApp.Services
{
    public class HeaderDelegatingHandler : DelegatingHandler
    {
        private readonly ITokenService _tokenService;
        private readonly IMessageHeaderService _headerService;
        private readonly IHttpContextAccessor _accessor;
        private readonly IConfiguration _config;

        public HeaderDelegatingHandler(ITokenService tokenService, IMessageHeaderService headerService, IHttpContextAccessor accessor, IConfiguration config)
        {
            _tokenService = tokenService;
            _headerService = headerService;
            _accessor = accessor;
            _config = config;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Get token from TokenService (not from browser storage)
            var token = await _tokenService.GetTokenAsync();

            // Add Authorization header if token exists
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            // Determine request type
            var isLoginRequest = request.RequestUri?.AbsolutePath.Contains("/auth/login") == true ||
                                request.RequestUri?.AbsolutePath.Contains("/Auth/Login") == true;

            // Inject MessageHeader
            MessageHeader header;
            if (isLoginRequest)
            {
                header = _headerService.CreateLoginHeader();
            }          
            else
            {
                header = _headerService.CreateRequestHeader(
                    _config["MessageHeader:Source"] ?? "blazor-client");
            }

            // Add as custom header  
            request.Headers.Add("MessageHeader", JsonSerializer.Serialize(header));
            // Add correlation ID for tracing
            //request.Headers.Add("X-Correlation-ID", Guid.NewGuid().ToString());
            request.Headers.Add("X-Request-Time", DateTime.UtcNow.ToString("o"));

            // Add security headers
            //request.Headers.Add("X-Client-Version", "1.0.0");
            //request.Headers.Add("X-Client-Name", "BlazorJsonSchemaAuth");

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
