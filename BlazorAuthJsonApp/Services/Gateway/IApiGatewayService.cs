using BlazorAuthJsonApp.Models.Shared;

namespace BlazorAuthJsonApp.Services.Gateway
{
    public interface IApiGatewayService
    {
        //Task<ApiResponse<TResponse>> PostAsync<TRequest, TResponse>(
        //    string endpoint,
        //    TRequest request,
        //    string? serviceName = null);    
        Task<ApiResponse<TResponse>> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            string? serviceName = null,
            bool includeMessageHeader = true);

        Task<ApiResponse<TResponse>> GetAsync<TResponse>(
            string endpoint,
            string? serviceName = null);

        Task<ApiResponse<TResponse>> PutAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            string? serviceName = null);

        Task<ApiResponse<TResponse>> DeleteAsync<TResponse>(
            string endpoint,
            string? serviceName = null);

    }
}
