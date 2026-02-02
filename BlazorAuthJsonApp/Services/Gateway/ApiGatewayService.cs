using BlazorAuthJsonApp.Models.Shared;
using BlazorAuthJsonApp.Services.Security;
using System.Text.Json;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using BlazorAuthJsonApp.Models;

namespace BlazorAuthJsonApp.Services.Gateway
{
    public class ApiGatewayService : IApiGatewayService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ApiGatewayService> _logger;
        private readonly IMessageHeaderService _headerService;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _config;

        private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;
        private readonly AsyncCircuitBreakerPolicy<HttpResponseMessage> _circuitBreakerPolicy;
        private readonly AsyncTimeoutPolicy _timeoutPolicy;

        public ApiGatewayService(
            HttpClient httpClient,
            ILogger<ApiGatewayService> logger,
            IMessageHeaderService headerService,
            ITokenService tokenService,
            IConfiguration config)
        {
            _httpClient = httpClient;
            _logger = logger;
            _headerService = headerService;
            _tokenService = tokenService;
            _config = config;

            // Configure Polly policies
            _retryPolicy = Policy
                .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                .Or<HttpRequestException>()
                .WaitAndRetryAsync(
                    retryCount: 3,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        _logger.LogWarning(
                            "Retry {RetryCount} after {TotalSeconds}s due to: {Exception}",
                            retryCount, timespan.TotalSeconds, outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                    });

            _circuitBreakerPolicy = Policy
                .HandleResult<HttpResponseMessage>(r => (int)r.StatusCode >= 500)
                .Or<HttpRequestException>()
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 5,
                    durationOfBreak: TimeSpan.FromSeconds(30),
                    onBreak: (result, breakDelay) =>
                    {
                        _logger.LogError($"Circuit broken for {breakDelay.TotalSeconds}s due to: {result.Exception?.Message ?? result.Result?.StatusCode.ToString()}");
                    },
                    onReset: () => _logger.LogInformation("Circuit reset"));

            // Configure HttpClient
            var baseUrl = _config["ApiSettings:BaseUrl"];  //_config["ApiSettings:GatewayUrl"] ??
            if (!string.IsNullOrEmpty(baseUrl))
            {
                _httpClient.BaseAddress = new Uri(baseUrl);
            }
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        //public async Task<ApiResponse<TResponse>> PostAsync<TRequest, TResponse>(
        //    string endpoint, TRequest request, string? serviceName = null)
        //{
        //    try
        //    {
        //        var header = _headerService.CreateRequestHeader(serviceName ?? "blazor-client");
        //        var jsonRequest = JsonSerializer.Serialize(new
        //        {
        //            messageHeader = header,
        //            data = request
        //        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        //        var content = new StringContent(jsonRequest, System.Text.Encoding.UTF8, "application/json");

        //        var response = await _circuitBreakerPolicy
        //            .WrapAsync(_timeoutPolicy)
        //            .ExecuteAsync(() => _httpClient.PostAsync(endpoint, content));

        //        if (response.IsSuccessStatusCode)
        //        {
        //            var json = await response.Content.ReadAsStringAsync();
        //            var result = JsonSerializer.Deserialize<ApiResponse<TResponse>>(json);
        //            return result ?? new ApiResponse<TResponse>
        //            {
        //                Success = false,
        //                ErrorMessage = "Failed to deserialize response"
        //            };
        //        }

        //        return await HandleErrorResponse<TResponse>(response);
        //    }
        //    catch (BrokenCircuitException)
        //    {
        //        return new ApiResponse<TResponse>
        //        {
        //            Success = false,
        //            ErrorMessage = "Service unavailable. Please try again later.",
        //            StatusCode = 503
        //        };
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "API call failed");
        //        return new ApiResponse<TResponse>
        //        {
        //            Success = false,
        //            ErrorMessage = $"Request failed: {ex.Message}",
        //            StatusCode = 0
        //        };
        //    }
        //}


        public async Task<ApiResponse<TResponse>> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            string? serviceName = null,
            bool includeMessageHeader = true)
        {
            try
            {
                // Wrap the request with message header if needed
                object requestBody = request;
                if (includeMessageHeader)
                {
                    var header = _headerService.CreateRequestHeader(serviceName ?? "blazor-client");
                    requestBody = new
                    {
                        messageHeader = header,
                        data = request
                    };
                }

                var jsonRequest = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });

                var content = new StringContent(jsonRequest, System.Text.Encoding.UTF8, "application/json");

                var response = await ExecuteWithPoliciesAsync(() =>
                    _httpClient.PostAsync(endpoint, content));

                return await ProcessResponse<TResponse>(response);
            }
            catch (BrokenCircuitException)
            {
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = "Service temporarily unavailable. Please try again later.",
                    StatusCode = 503
                };
            }
            catch (TaskCanceledException)
            {
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = "Request timeout. Please try again.",
                    StatusCode = 408
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API POST request failed for endpoint: {Endpoint}", endpoint);
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = $"Request failed: {ex.Message}",
                    StatusCode = 0
                };
            }
        }

        public async Task<ApiResponse<TResponse>> GetAsync<TResponse>(
            string endpoint,
            string? serviceName = null)
        {
            try
            {
                var response = await ExecuteWithPoliciesAsync(() =>
                    _httpClient.GetAsync(endpoint));

                return await ProcessResponse<TResponse>(response);
            }
            catch (BrokenCircuitException)
            {
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = "Service temporarily unavailable.",
                    StatusCode = 503
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API GET request failed for endpoint: {Endpoint}", endpoint);
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = $"Request failed: {ex.Message}",
                    StatusCode = 0
                };
            }
        }

        public async Task<ApiResponse<TResponse>> PutAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            string? serviceName = null)
        {
            try
            {
                var header = _headerService.CreateRequestHeader(serviceName ?? "blazor-client");
                var requestBody = new
                {
                    messageHeader = header,
                    data = request
                };

                var jsonRequest = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var content = new StringContent(jsonRequest, System.Text.Encoding.UTF8, "application/json");

                var response = await ExecuteWithPoliciesAsync(() =>
                    _httpClient.PutAsync(endpoint, content));

                return await ProcessResponse<TResponse>(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API PUT request failed for endpoint: {Endpoint}", endpoint);
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = $"Request failed: {ex.Message}",
                    StatusCode = 0
                };
            }
        }

        public async Task<ApiResponse<TResponse>> DeleteAsync<TResponse>(
            string endpoint,
            string? serviceName = null)
        {
            try
            {
                var response = await ExecuteWithPoliciesAsync(() =>
                    _httpClient.DeleteAsync(endpoint));

                return await ProcessResponse<TResponse>(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API DELETE request failed for endpoint: {Endpoint}", endpoint);
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = $"Request failed: {ex.Message}",
                    StatusCode = 0
                };
            }
        }


        private async Task<ApiResponse<TResponse>> HandleErrorResponse<TResponse>(HttpResponseMessage response)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("API error {StatusCode}: {Error}", response.StatusCode, errorContent);

            try
            {
                var error = JsonSerializer.Deserialize<TResponse>(errorContent);
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = error?.ToString() ?? $"HTTP {response.StatusCode}", //  error?.Message ?? $"HTTP {response.StatusCode}",
                    StatusCode = (int)response.StatusCode,
                   // ValidationErrors = error?.ValidationErrors
                };
            }
            catch
            {
                return new ApiResponse<TResponse>
                {
                    Success = false,
                    ErrorMessage = $"HTTP {response.StatusCode}: {errorContent}",
                    StatusCode = (int)response.StatusCode
                };
            }
        }

        #region Private Methods

        private async Task<HttpResponseMessage> ExecuteWithPoliciesAsync(
            Func<Task<HttpResponseMessage>> action)
        {
            // Combine retry and circuit breaker policies
            var policyWrap = Policy.WrapAsync(_retryPolicy, _circuitBreakerPolicy);
            return await policyWrap.ExecuteAsync(action);
        }

        private async Task<ApiResponse<TResponse>> ProcessResponse<TResponse>(HttpResponseMessage response)
        {
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    var result = JsonSerializer.Deserialize<TResponse>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    return new ApiResponse<TResponse>
                    {
                        Success = true,
                        Data = result,
                        StatusCode = (int)response.StatusCode
                    };
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Failed to deserialize response: {Content}", responseContent);
                    return new ApiResponse<TResponse>
                    {
                        Success = false,
                        ErrorMessage = "Failed to parse server response",
                        StatusCode = (int)response.StatusCode,
                        RawResponse = responseContent
                    };
                }
            }
            else
            {
                // Try to parse error response
                try
                {
                    var errorResponse = JsonSerializer.Deserialize<ApiResponse<TResponse>>(responseContent)
                        ?? new ApiResponse<TResponse>();

                    errorResponse.Success = false;
                    errorResponse.StatusCode = (int)response.StatusCode;
                    errorResponse.RawResponse = responseContent;

                    return errorResponse;
                }
                catch
                {
                    return new ApiResponse<TResponse>
                    {
                        Success = false,
                        ErrorMessage = $"HTTP {(int)response.StatusCode}: {responseContent}",
                        StatusCode = (int)response.StatusCode,
                        RawResponse = responseContent
                    };
                }
            }
        }

        public Task<ApiResponse<TResponse>> PostAsync<TRequest, TResponse>(string endpoint, TRequest request, string? serviceName = null)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}
