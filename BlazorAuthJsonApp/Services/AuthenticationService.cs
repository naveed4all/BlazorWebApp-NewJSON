using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using BlazorAuthJsonApp.Helpers;
using BlazorAuthJsonApp.Models;
using BlazorAuthJsonApp.Models.BlazorJsonSchemaAuth.Models;

namespace BlazorAuthJsonApp.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthenticationService> _logger;
        private string? _currentToken;

        public AuthenticationService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<AuthenticationService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;

            var baseUrl = _configuration["ApiSettings:BaseUrl"];
            if (!string.IsNullOrEmpty(baseUrl))
            {
                _httpClient.BaseAddress = new Uri(baseUrl);
            }
        }

        public async Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request)
        {
            try
            {
                _logger.LogInformation("Attempting login for user: {UserName}",
                    request.UserCredentials.UserName);

                // Ensure message header is populated
                if (request.MessageHeader == null)
                {
                    request.MessageHeader = new MessageHeader();
                }
                else
                {
                    request.MessageHeader = new MessageHeader
                    {
                        MessageId = "3fa85f64-5717-4562-b3fc-2c963f66afa6" ?? Guid.NewGuid().ToString(),
                        CorrelationId = "3fa85f64-5717-4562-b3fc-2c963f66afa6" ?? Guid.NewGuid().ToString(),
                        MessageTimeStamp = DateTime.UtcNow,
                        Source = "string",
                        TotalRecords = 0,
                        Priority = new MessagePriority
                        {
                            MessagePriorityId = 0,
                            Code = "string",
                            Description = "string",
                            IsActive = true
                        },
                        Sorting = new SortingInfo
                        {
                            Field = "string",
                            Order = new SortOrder
                            {
                                Code = "string",
                                Description = "string"
                            },
                            Nulls = 0
                        },
                        Metadata = "string"
                    };

                }

                var endpoint = _configuration["ApiSettings:LoginEndpoint"] ?? "/api/auth/login";

                var response = await _httpClient.PostAsJsonAsync(endpoint, request);

                if (response.IsSuccessStatusCode)
                {
                    var loginResponse = await response.Content
                        .ReadFromJsonAsync<LoginResponse>();

                    if (loginResponse?.Data?.Token?.Token != null)
                    {
                        _currentToken = loginResponse.Data.Token.Token;
                        _httpClient.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue(
                                "Bearer", _currentToken);

                        _logger.LogInformation("Login successful for user: {UserName}",
                            request.UserCredentials.UserName);
                    }

                    return new ApiResponse<LoginResponse>
                    {
                        Success = true,
                        Data = loginResponse,
                        StatusCode = (int)response.StatusCode
                    };
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Login failed with status {StatusCode}: {Error}",
                        response.StatusCode, errorContent);

                    return new ApiResponse<LoginResponse>
                    {
                        Success = false,
                        ErrorMessage = $"Login failed: {response.StatusCode}",
                        StatusCode = (int)response.StatusCode
                    };
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Network error during login");
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    ErrorMessage = $"Network error: {ex.Message}",
                    StatusCode = 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during login");
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    ErrorMessage = $"Unexpected error: {ex.Message}",
                    StatusCode = 0
                };
            }
        }

        public Task LogoutAsync()
        {
            _currentToken = null;
            _httpClient.DefaultRequestHeaders.Authorization = null;
            _logger.LogInformation("User logged out");
            return Task.CompletedTask;
        }

        public Task<bool> ValidateTokenAsync(string token)
        {
            // Implement token validation logic
            return Task.FromResult(!string.IsNullOrEmpty(token));
        }

        public string? GetCurrentToken() => _currentToken;

        public bool IsAuthenticated() => !string.IsNullOrEmpty(_currentToken);
    }
}