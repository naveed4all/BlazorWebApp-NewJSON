using BlazorAuthJsonApp.Helpers;
using BlazorAuthJsonApp.Models;
using BlazorAuthJsonApp.Models.BlazorJsonSchemaAuth.Models;

namespace BlazorAuthJsonApp.Services
{
    public interface IAuthenticationService
    {
        Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request);
        Task LogoutAsync();
        Task<bool> ValidateTokenAsync(string token);
        string? GetCurrentToken();
        bool IsAuthenticated();
    }
}
