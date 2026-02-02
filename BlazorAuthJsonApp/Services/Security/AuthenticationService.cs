using BlazorAuthJsonApp.Models;
using BlazorAuthJsonApp.Models.BlazorJsonSchemaAuth.Models;
using BlazorAuthJsonApp.Models.Shared;
using BlazorAuthJsonApp.Services.StateManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace BlazorAuthJsonApp.Services.Security
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthenticationService> _logger;
        private readonly ITokenService _tokenService;
        private readonly IMessageHeaderService _headerService;
        private readonly IAppStateService _stateService;
        private string? _currentToken;

        public AuthenticationService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<AuthenticationService> logger,
            ITokenService tokenService,
            IMessageHeaderService headerService,
            IAppStateService stateService)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            _tokenService = tokenService;
            _headerService = headerService;
            _stateService = stateService;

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
                    request.MessageHeader = _headerService.CreateLoginHeader();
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
                        // Store token using TokenService (server-side only)
                        var expiry = GetTokenExpiry(loginResponse.Data.Token.Token);
                        await _tokenService.SetTokenAsync(loginResponse.Data.Token.Token, expiry);

                        // Store session ID
                        if (!string.IsNullOrEmpty(loginResponse.Data.Session?.Session?.Id))
                        {
                            await _tokenService.SetSessionIdAsync(loginResponse.Data.Session.Session.Id);
                        }

                        // Update global state
                        _stateService.SetUser(loginResponse.Data.User);
                        _stateService.SetAuthenticationState(true);


                        //_httpClient.DefaultRequestHeaders.Authorization =
                        //    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        //        "Bearer", _currentToken);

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

        
        public async Task LogoutAsync()
        {
            try
            {
                // Optionally call logout endpoint
                var endpoint = _configuration["ApiSettings:LogoutEndpoint"];
                if (!string.IsNullOrEmpty(endpoint))
                {
                    var token = await _tokenService.GetTokenAsync();
                    if (!string.IsNullOrEmpty(token))
                    {
                        var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                        await _httpClient.SendAsync(request);
                    }
                }

                // Clear all server-side tokens
                await _tokenService.ClearTokenAsync();

                // Clear application state
                _stateService.ClearAuthenticationState();
                _stateService.ClearUser();

                _logger.LogInformation("User logged out successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
                // Still clear local state even if API call fails
                await _tokenService.ClearTokenAsync();
                _stateService.ClearAuthenticationState();
            }
        }
      
        public async Task<bool> ValidateTokenAsync(string token)
        {
            // Implement token validation logic          
            return await _tokenService.IsTokenValidAsync();
        }

        public async Task<string> GetCurrentTokenAsync()
        {
            return await _tokenService.GetTokenAsync();
        }

        public async Task<bool> IsAuthenticatedAsync()
        {
            return await _tokenService.IsTokenValidAsync();
        }


        public async Task<ApiResponse<LoginResponse>> RefreshSessionAsync()
        {
            var token = await _tokenService.GetTokenAsync();
            if (string.IsNullOrEmpty(token))
                return new ApiResponse<LoginResponse> { Success = false, ErrorMessage = "No token found" };

            try
            {
                var endpoint = _configuration["ApiSettings:RefreshEndpoint"] ?? "/api/auth/refresh";
                var response = await _httpClient.PostAsync(endpoint, null);

                if (response.IsSuccessStatusCode)
                {
                    var refreshResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();
                    if (refreshResponse?.Data?.Token?.Token != null)
                    {
                        await _tokenService.RefreshTokenAsync(refreshResponse.Data.Token.Token);
                        return new ApiResponse<LoginResponse>
                        {
                            Success = true,
                            Data = refreshResponse,
                            StatusCode = (int)response.StatusCode
                        };
                    }
                }

                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    ErrorMessage = "Failed to refresh session",
                    StatusCode = (int)response.StatusCode
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh session");
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<ApiResponse<bool>> ValidateSessionAsync()
        {
            var isValid = await _tokenService.IsTokenValidAsync();
            return new ApiResponse<bool>
            {
                Success = true,
                Data = isValid,
                StatusCode = isValid ? 200 : 401
            };
        }

        #region Private Methods

        private DateTime? GetTokenExpiry(string jwtToken)
        {
            try
            {
                var parts = jwtToken.Split('.');
                if (parts.Length != 3) return null;

                var payload = parts[1];
                var jsonBytes = Base64UrlDecode(payload);
                using var jsonDoc = JsonDocument.Parse(jsonBytes);

                if (jsonDoc.RootElement.TryGetProperty("exp", out var expProperty))
                {
                    var expTimestamp = expProperty.GetInt64();
                    return DateTimeOffset.FromUnixTimeSeconds(expTimestamp).UtcDateTime;
                }
            }
            catch
            {
                return DateTime.UtcNow.AddMinutes(15);
            }

            return null;
        }

        //private DateTime? GetTokenExpiry(string token)
        //{
        //    try
        //    {
        //        var handler = new JwtSecurityTokenHandler();
        //        if (handler.CanReadToken(token))
        //        {
        //            var jwtToken = handler.ReadJwtToken(token);
        //            return jwtToken.ValidTo;
        //        }
        //    }
        //    catch
        //    {
        //        return DateTime.UtcNow.AddMinutes(15);
        //    }
        //    return null;
        //}


        private static byte[] Base64UrlDecode(string input)
        {
            var output = input;
            output = output.Replace('-', '+').Replace('_', '/');

            switch (output.Length % 4)
            {
                case 2: output += "=="; break;
                case 3: output += "="; break;
            }

            return Convert.FromBase64String(output);
        }

        #endregion

    }
}