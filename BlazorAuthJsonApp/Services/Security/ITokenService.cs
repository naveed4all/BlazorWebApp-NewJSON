namespace BlazorAuthJsonApp.Services.Security
{
    public interface ITokenService
    {
        Task<string> GetTokenAsync();
        Task SetTokenAsync(string token, DateTime? expiry = null);
        Task ClearTokenAsync();
        Task<bool> IsTokenValidAsync();
        Task<string> GetSessionIdAsync();
        Task SetSessionIdAsync(string sessionId);
        Task RefreshTokenAsync(string newToken);
        Task<DateTime?> GetTokenExpiryAsync();
        Task<bool> IsTokenExpiredAsync();
    }
}
