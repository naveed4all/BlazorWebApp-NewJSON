using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BlazorAuthJsonApp.Services.Security
{
    public class TokenService : ITokenService
    {
        private const string TOKEN_KEY = "auth_token";
        private const string SESSION_KEY = "session_id";
        private const string TOKEN_EXPIRY_KEY = "token_expiry";
        private const string REFRESH_TOKEN_KEY = "refresh_token";

        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<TokenService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Server-side encryption key (stored in appsettings or key vault)
        private readonly byte[] _encryptionKey;
        private readonly TimeSpan _defaultTokenLifetime = TimeSpan.FromMinutes(15);

        public TokenService(
            IMemoryCache memoryCache,
            ILogger<TokenService> logger,
            IConfiguration configuration,
             IHttpContextAccessor httpContextAccessor)
        {
            _memoryCache = memoryCache;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _encryptionKey = Encoding.UTF8.GetBytes(configuration["Security:EncryptionKey"]
                ?? "default-32-byte-encryption-key-here!");
        }

        /// <summary>
        /// Gets token from server-side memory cache (not browser storage)
        /// </summary>
        public async Task<string> GetTokenAsync()
        {
            try
            {
                // First check memory cache (fastest)
                if (_memoryCache.TryGetValue(TOKEN_KEY, out string cachedToken)
                    && !string.IsNullOrEmpty(cachedToken))
                {
                    return cachedToken;
                }

                // Fallback to encrypted session storage (still server-side)
                var session = _httpContextAccessor.HttpContext?.Session;
                if (session != null && session.IsAvailable)
                {                    
                    var encryptedToken = session.GetString(TOKEN_KEY);

                    if (!string.IsNullOrEmpty(encryptedToken))
                    {
                        var decryptedToken = DecryptToken(encryptedToken);

                        // Cache in memory for performance
                        var expiry = await GetTokenExpiryAsync();
                        var cacheDuration = expiry.HasValue
                            ? expiry.Value - DateTime.UtcNow
                            : _defaultTokenLifetime;

                        if (cacheDuration > TimeSpan.Zero)
                        {
                            _memoryCache.Set(TOKEN_KEY, decryptedToken, cacheDuration);
                        }

                        return decryptedToken;
                    }                                       
                }

                return string.Empty;
            }
            catch (CryptographicException ex)
            {
                _logger.LogError(ex, "Token decryption failed. Clearing stored tokens.");
                await ClearTokenAsync();
                return string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve token");
                return string.Empty;
            }
        }

        /// <summary>
        /// Stores token in server-side memory with encrypted fallback
        /// </summary>
        public async Task SetTokenAsync(string token, DateTime? expiry = null)
        {
            if (string.IsNullOrEmpty(token))
            {
                await ClearTokenAsync();
                return;
            }

            try
            {
                // Encrypt and store in session
                var encryptedToken = EncryptToken(token);
                var session = _httpContextAccessor.HttpContext?.Session;

                if (session != null && session.IsAvailable)
                {
                    session.SetString(TOKEN_KEY, encryptedToken);

                    // Store expiry if provided
                    if (expiry.HasValue)
                    {
                        session.SetString(TOKEN_EXPIRY_KEY, expiry.Value.ToString("o"));
                    }

                    // Cache in memory with appropriate duration
                    var cacheDuration = expiry.HasValue
                        ? expiry.Value - DateTime.UtcNow
                        : _defaultTokenLifetime;

                    if (cacheDuration > TimeSpan.Zero)
                    {
                        _memoryCache.Set(TOKEN_KEY, token, cacheDuration);
                    }

                    await session.CommitAsync();
                    _logger.LogDebug("Token stored successfully");
                }
                else
                {
                    _logger.LogWarning("Session is not available for storing token.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to store token");
                throw;
            }
        }

        public async Task ClearTokenAsync()
        {
            try
            {
                // Clear memory cache
                _memoryCache.Remove(TOKEN_KEY);
                _memoryCache.Remove(SESSION_KEY);
                _memoryCache.Remove(TOKEN_EXPIRY_KEY);
                _memoryCache.Remove(REFRESH_TOKEN_KEY);

                // Clear session storage
                var session = _httpContextAccessor.HttpContext?.Session;
                if (session != null && session.IsAvailable)
                {
                    session.Remove(TOKEN_KEY);
                    session.Remove(SESSION_KEY);
                    session.Remove(TOKEN_EXPIRY_KEY);
                    session.Remove(REFRESH_TOKEN_KEY);
                    await session.CommitAsync();
                }

                _logger.LogInformation("Token cleared successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to clear token");
            }
        }

        public async Task<bool> IsTokenValidAsync()
        {
            try
            {
                var token = await GetTokenAsync();
                if (string.IsNullOrEmpty(token)) return false;

                // Check if token is expired
                if (await IsTokenExpiredAsync())
                {
                    await ClearTokenAsync();
                    return false;
                }
              
                return IsValidJwtStructure(token);
            }
            catch
            {
                return false;
            }
        }

        public async Task<string> GetSessionIdAsync()
        {
            if (_memoryCache.TryGetValue(SESSION_KEY, out string sessionId))
                return sessionId;

            var session = _httpContextAccessor.HttpContext?.Session;
            if (session != null && session.IsAvailable)
            {
                return session.GetString(SESSION_KEY) ?? string.Empty;
            }
            return string.Empty;
        }

        public async Task SetSessionIdAsync(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId)) return;
            _memoryCache.Set(SESSION_KEY, sessionId, TimeSpan.FromHours(1));
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session != null && session.IsAvailable)
            {
                session.SetString(SESSION_KEY, sessionId);
                await session.CommitAsync();
            }
        }

        public async Task RefreshTokenAsync(string newToken)
        {
            await SetTokenAsync(newToken);
            _logger.LogInformation("Token refreshed successfully");
        }

        public async Task<DateTime?> GetTokenExpiryAsync()
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session != null && session.IsAvailable)
            {
                var expiryString = session.GetString(TOKEN_EXPIRY_KEY);
                if (!string.IsNullOrEmpty(expiryString) &&
                    DateTime.TryParse(expiryString, out DateTime expiry))
                {
                    return expiry.ToUniversalTime();
                }
            }
            return null;
        }

        public async Task<bool> IsTokenExpiredAsync()
        {
            var expiry = await GetTokenExpiryAsync();
            return expiry.HasValue && expiry.Value <= DateTime.UtcNow;
        }


        #region Private Encryption Methods

        private bool IsValidJwtStructure(string token)
        {
            try
            {
                var parts = token.Split('.');
                if (parts.Length != 3) return false;

                // Decode payload to check structure
                var payload = Base64UrlDecode(parts[1]);
                using var jsonDoc = JsonDocument.Parse(payload);

                // Check for essential JWT claims
                return jsonDoc.RootElement.TryGetProperty("exp", out _);
            }
            catch
            {
                return false;
            }
        }

        private string EncryptToken(string token)
        {
            using var aes = Aes.Create();
            aes.Key = _encryptionKey;
            aes.GenerateIV();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var encryptor = aes.CreateEncryptor();
            var tokenBytes = Encoding.UTF8.GetBytes(token);
            var encryptedBytes = encryptor.TransformFinalBlock(tokenBytes, 0, tokenBytes.Length);

            // Combine IV + encrypted data
            var result = new byte[aes.IV.Length + encryptedBytes.Length];
            Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
            Buffer.BlockCopy(encryptedBytes, 0, result, aes.IV.Length, encryptedBytes.Length);

            return Convert.ToBase64String(result);
        }

        private string DecryptToken(string encryptedToken)
        {
            var fullCipher = Convert.FromBase64String(encryptedToken);

            using var aes = Aes.Create();
            aes.Key = _encryptionKey;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            // Extract IV (first 16 bytes)
            var iv = new byte[16];
            Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
            aes.IV = iv;

            // Extract encrypted data
            var cipher = new byte[fullCipher.Length - iv.Length];
            Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);

            using var decryptor = aes.CreateDecryptor();
            var decryptedBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);

            return Encoding.UTF8.GetString(decryptedBytes);
        }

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
