using System;
using System.Collections.Generic;
using System.Text;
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
            if (string.IsNullOrWhiteSpace(apiConfig.Auth_URL))
            {
                _logger.LogWarning($"No auth endpoint configured for API: {apiConfig.API_Name}");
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

                var tokenResponse = RequestToken(apiConfig);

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

        private TokenResponse RequestToken(ApiConfiguration apiConfig)
        {
            var authHeaders = new Dictionary<string, string>();
            string authBody;

            var rawBody = BuildAuthRequestBody(apiConfig);

            if (rawBody != null && rawBody.Contains("=") && !rawBody.TrimStart().StartsWith("{"))
            {
                authHeaders["Content-Type"] = "application/x-www-form-urlencoded";
                authBody = rawBody;
            }
            else
            {
                authHeaders["Content-Type"] = "application/json";
                authBody = rawBody;
            }

            authHeaders["User-Agent"] = "DynamicApiIntegrationService/1.0";
            authHeaders["Accept"] = "*/*";

            if (string.Equals(apiConfig.Authentication_Type, "Basic", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(apiConfig.Username))
            {
                var credentials = Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{apiConfig.Username}:{apiConfig.Password ?? ""}"));
                authHeaders["Authorization"] = $"Basic {credentials}";
            }

            var bodyPreview = authBody?.Length > 300 ? authBody.Substring(0, 300) + "..." : authBody;
            _logger.LogInfo($"Sending auth request to {apiConfig.Auth_URL} | Method: POST | Content-Type: {authHeaders["Content-Type"]} | Body: {bodyPreview}");

            var response = _httpClientManager.SendRequest(
                apiConfig.Auth_URL,
                apiConfig.Auth_HTTP_Method ?? "POST",
                authBody,
                authHeaders,
                timeoutSec: 30
            );

            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                _logger.LogError($"Auth request failed. Status: {(int?)response.StatusCode} | Error: {response.ErrorMessage}");
                return null;
            }

            return ParseTokenResponse(response.Content, apiConfig);
        }

        private string BuildAuthRequestBody(ApiConfiguration apiConfig)
        {
            if (!string.IsNullOrWhiteSpace(apiConfig.Auth_RequestBody))
            {
                var body = apiConfig.Auth_RequestBody;
                body = body.Replace("{Username}", apiConfig.Username ?? "");
                body = body.Replace("{Password}", apiConfig.Password ?? "");
                body = body.Replace("{ClientId}", apiConfig.Auth_ClientId ?? "");
                body = body.Replace("{ClientSecret}", apiConfig.Auth_ClientSecret ?? "");
                body = body.Replace("{Scope}", apiConfig.Auth_Scope ?? "");
                body = body.Replace("{GrantType}", apiConfig.Auth_GrantType ?? "client_credentials");
                return body;
            }

            var defaultBody = new
            {
                username = apiConfig.Username,
                password = apiConfig.Password,
                client_id = apiConfig.Auth_ClientId,
                client_secret = apiConfig.Auth_ClientSecret,
                grant_type = apiConfig.Auth_GrantType ?? "client_credentials",
                scope = apiConfig.Auth_Scope
            };
            return JsonConvert.SerializeObject(defaultBody, Newtonsoft.Json.Formatting.None);
        }

        private TokenResponse ParseTokenResponse(string responseContent, ApiConfiguration apiConfig)
        {
            try
            {
                var json = JObject.Parse(responseContent);

                var token = json.SelectToken(apiConfig.Token_Field_Path ?? "access_token")?.ToString();

                int? expiresIn = null;
                if (!string.IsNullOrWhiteSpace(apiConfig.Expiry_Field_Path))
                {
                    var expiryToken = json.SelectToken(apiConfig.Expiry_Field_Path);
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
                var preview = responseContent?.Length > 500
                    ? responseContent.Substring(0, 500)
                    : responseContent;
                _logger.LogError($"Failed to parse token response JSON. Response preview (first 500 chars): {preview}", ex);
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
