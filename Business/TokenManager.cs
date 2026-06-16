using System;
using DynamicApiIntegrationService.DataAccess;
using DynamicApiIntegrationService.Integration;
using DynamicApiIntegrationService.Logging;
using DynamicApiIntegrationService.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DynamicApiIntegrationService.Business
{
    public class TokenManager : IDisposable
    {
        private readonly ApiRepository _repository;
        private readonly HttpClientManager _httpClientManager;
        private readonly Logger _logger;
        private readonly object _tokenLock = new object();
        private bool _disposed;

        public TokenManager()
        {
            _repository = new ApiRepository();
            _httpClientManager = new HttpClientManager();
            _logger = Logger.Instance;
        }

        public string GetValidToken(ApiConfiguration apiConfig)
        {
            var authConfig = _repository.GetAuthenticationConfig(apiConfig.API_Id);

            if (authConfig == null)
            {
                _logger.LogWarning($"No authentication config found for API: {apiConfig.API_Name}");
                return null;
            }

            var cachedToken = _repository.GetValidToken(apiConfig.API_Id);

            if (cachedToken != null)
            {
                _logger.LogInfo($"Using cached token for API: {apiConfig.API_Name}");
                return cachedToken.Access_Token;
            }

            lock (_tokenLock)
            {
                var doubleCheckToken = _repository.GetValidToken(apiConfig.API_Id);
                if (doubleCheckToken != null)
                {
                    return doubleCheckToken.Access_Token;
                }

                var tokenResponse = RequestToken(authConfig);

                if (tokenResponse != null && !string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
                {
                    _repository.SaveToken(
                        apiConfig.API_Id,
                        tokenResponse.AccessToken,
                        tokenResponse.TokenType,
                        tokenResponse.ExpiresIn
                    );

                    _logger.LogInfo($"New token obtained for API: {apiConfig.API_Name}");
                    return tokenResponse.AccessToken;
                }

                _logger.LogError($"Failed to obtain token for API: {apiConfig.API_Name}");
                return null;
            }
        }

        private TokenResponse RequestToken(AuthenticationConfig authConfig)
        {
            var authBody = BuildAuthRequestBody(authConfig);

            var response = _httpClientManager.SendRequest(
                authConfig.Auth_URL,
                authConfig.Auth_HTTP_Method,
                authBody,
                timeoutSec: 30
            );

            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                _logger.LogError($"Auth request failed: {response.ErrorMessage}");
                return null;
            }

            return ParseTokenResponse(response.Content, authConfig);
        }

        private string BuildAuthRequestBody(AuthenticationConfig authConfig)
        {
            if (!string.IsNullOrWhiteSpace(authConfig.Auth_RequestBody))
            {
                var body = authConfig.Auth_RequestBody;
                body = body.Replace("{Username}", authConfig.Auth_Username ?? "");
                body = body.Replace("{Password}", authConfig.Auth_Password ?? "");
                body = body.Replace("{ClientId}", authConfig.Auth_ClientId ?? "");
                body = body.Replace("{ClientSecret}", authConfig.Auth_ClientSecret ?? "");
                body = body.Replace("{Scope}", authConfig.Auth_Scope ?? "");
                body = body.Replace("{GrantType}", authConfig.Auth_GrantType ?? "client_credentials");
                return body;
            }

            var defaultBody = new
            {
                username = authConfig.Auth_Username,
                password = authConfig.Auth_Password,
                client_id = authConfig.Auth_ClientId,
                client_secret = authConfig.Auth_ClientSecret,
                grant_type = authConfig.Auth_GrantType ?? "client_credentials",
                scope = authConfig.Auth_Scope
            };
            return JsonConvert.SerializeObject(defaultBody, Newtonsoft.Json.Formatting.None);
        }

        private TokenResponse ParseTokenResponse(string responseContent, AuthenticationConfig authConfig)
        {
            try
            {
                var json = JObject.Parse(responseContent);

                var token = json.SelectToken(authConfig.Token_Field_Path)?.ToString();

                int? expiresIn = null;
                if (!string.IsNullOrWhiteSpace(authConfig.Expiry_Field_Path))
                {
                    var expiryToken = json.SelectToken(authConfig.Expiry_Field_Path);
                    if (expiryToken != null && int.TryParse(expiryToken.ToString(), out var expiry))
                    {
                        expiresIn = expiry;
                    }
                }

                if (string.IsNullOrWhiteSpace(token))
                {
                    token = json["access_token"]?.ToString();
                    if (json["expires_in"] != null)
                    {
                        expiresIn = json["expires_in"].Value<int>();
                    }
                }

                return new TokenResponse
                {
                    AccessToken = token,
                    TokenType = json["token_type"]?.ToString() ?? "Bearer",
                    ExpiresIn = expiresIn,
                    ExpiryUtc = expiresIn.HasValue
                        ? DateTime.UtcNow.AddSeconds(expiresIn.Value)
                        : (DateTime?)null,
                    Scope = json["scope"]?.ToString()
                };
            }
            catch (JsonException ex)
            {
                _logger.LogError("Failed to parse token response JSON", ex);
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _repository?.Dispose();
            _httpClientManager?.Dispose();
            _disposed = true;
        }
    }
}
