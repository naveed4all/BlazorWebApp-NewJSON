using BlazorAuthJsonApp.Models;
using BlazorAuthJsonApp.Models.BlazorJsonSchemaAuth.Models;
using BlazorAuthJsonApp.Models.Shared;

namespace BlazorAuthJsonApp.Services.Security
{
    public interface IAuthenticationService
    {
        Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request);
        Task LogoutAsync();
        Task<bool> ValidateTokenAsync(string token);
        Task<string> GetCurrentTokenAsync();
        Task<bool> IsAuthenticatedAsync();
        Task<ApiResponse<LoginResponse>> RefreshSessionAsync();
        Task<ApiResponse<bool>> ValidateSessionAsync();
       
    }
}
