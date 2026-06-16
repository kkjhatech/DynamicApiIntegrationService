using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using DynamicApiIntegrationService.Logging;
using DynamicApiIntegrationService.Models;

namespace DynamicApiIntegrationService.Integration
{
    public class HttpClientManager : IDisposable
    {
        private readonly Logger _logger;
        private readonly RetryHandler _retryHandler;
        private bool _disposed;

        public HttpClientManager(int timeoutSec = 30, int maxRetries = 3, int retryDelayMs = 1000)
        {
            _logger = Logger.Instance;
            _retryHandler = new RetryHandler(maxRetries, retryDelayMs);
        }

        public ApiResponse SendRequest(
            string url,
            string httpMethod,
            string requestBody = null,
            Dictionary<string, string> headers = null,
            int? timeoutSec = null)
        {
            var sw = Stopwatch.StartNew();
            var requestedAt = DateTime.UtcNow;

            try
            {
                return _retryHandler.ExecuteWithRetry(
                    () =>
                    {
                        var request = (HttpWebRequest)WebRequest.Create(url);
                        request.Method = httpMethod?.ToUpperInvariant() ?? "GET";
                        request.ContentType = "application/json";
                        request.KeepAlive = true;

                        if (timeoutSec.HasValue)
                        {
                            request.Timeout = timeoutSec.Value * 1000;
                            request.ReadWriteTimeout = timeoutSec.Value * 1000;
                        }

                        if (headers != null)
                        {
                            foreach (var header in headers)
                            {
                                if (string.Equals(header.Key, "Content-Type", StringComparison.OrdinalIgnoreCase))
                                {
                                    request.ContentType = header.Value;
                                }
                                else
                                {
                                    request.Headers[header.Key] = header.Value;
                                }
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(requestBody) &&
                            (httpMethod?.Equals("POST", StringComparison.OrdinalIgnoreCase) == true ||
                             httpMethod?.Equals("PUT", StringComparison.OrdinalIgnoreCase) == true ||
                             httpMethod?.Equals("PATCH", StringComparison.OrdinalIgnoreCase) == true ||
                             httpMethod?.Equals("DELETE", StringComparison.OrdinalIgnoreCase) == true))
                        {
                            var data = Encoding.UTF8.GetBytes(requestBody);
                            request.ContentLength = data.Length;
                            using (var stream = request.GetRequestStream())
                            {
                                stream.Write(data, 0, data.Length);
                            }
                        }

                        HttpWebResponse response = null;
                        try
                        {
                            response = (HttpWebResponse)request.GetResponse();
                        }
                        catch (WebException ex)
                        {
                            response = (HttpWebResponse)ex.Response;
                            if (response == null)
                            {
                                throw;
                            }
                        }

                        sw.Stop();
                        string content;
                        using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                        {
                            content = reader.ReadToEnd();
                        }

                        var statusCode = response.StatusCode;
                        var isSuccess = (int)statusCode >= 200 && (int)statusCode < 300;
                        response.Close();

                        return new ApiResponse
                        {
                            IsSuccess = isSuccess,
                            StatusCode = statusCode,
                            Content = content,
                            DurationMs = sw.ElapsedMilliseconds,
                            RequestedAt = requestedAt,
                            RespondedAt = DateTime.UtcNow
                        };
                    },
                    $"HTTP {httpMethod} {url}");
            }
            catch (RetryFailedException ex)
            {
                sw.Stop();
                _logger.LogError($"HTTP request failed after retries: {url}", ex);
                return new ApiResponse
                {
                    IsSuccess = false,
                    ErrorMessage = ex.InnerException?.Message ?? ex.Message,
                    DurationMs = sw.ElapsedMilliseconds,
                    RequestedAt = requestedAt,
                    RespondedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError($"HTTP request exception: {url}", ex);
                return new ApiResponse
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    DurationMs = sw.ElapsedMilliseconds,
                    RequestedAt = requestedAt,
                    RespondedAt = DateTime.UtcNow
                };
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
        }
    }
}
