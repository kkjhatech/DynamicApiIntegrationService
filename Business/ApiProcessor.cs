using System;
using System.Collections.Generic;
using System.Diagnostics;
using DynamicApiIntegrationService.DataAccess;
using DynamicApiIntegrationService.Integration;
using DynamicApiIntegrationService.Logging;
using DynamicApiIntegrationService.Models;

namespace DynamicApiIntegrationService.Business
{
    public class ApiProcessor : IDisposable
    {
        private readonly ApiRepository _repository;
        private readonly TokenManager _tokenManager;
        private readonly RequestBuilder _requestBuilder;
        private readonly HttpClientManager _httpClientManager;
        private readonly Logger _logger;
        private bool _disposed;

        public ApiProcessor()
        {
            _repository = new ApiRepository();
            _tokenManager = new TokenManager();
            _requestBuilder = new RequestBuilder();
            _httpClientManager = new HttpClientManager();
            _logger = Logger.Instance;
        }

        public void ProcessAllApis()
        {
            try
            {
                _logger.LogInfo("Starting API processing cycle.");

                var activeApis = _repository.GetActiveApiConfigurations();

                _logger.LogInfo($"Found {activeApis.Count} active API(s) to process.");

                foreach (var api in activeApis)
                {
                    ProcessSingleApi(api);
                }

                _logger.LogInfo("API processing cycle completed.");
            }
            catch (Exception ex)
            {
                _logger.LogError("Critical error in API processing cycle", ex);
                _repository.LogError(
                    null, "ApiProcessor.ProcessAllApis",
                    ex.Message, ex.StackTrace);
            }
        }

        private void ProcessSingleApi(ApiConfiguration apiConfig)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                _logger.LogInfo($"Processing API: {apiConfig.API_Name}");

                string accessToken = null;
                if (apiConfig.Authentication_Type.Equals("Bearer", StringComparison.OrdinalIgnoreCase) ||
                    apiConfig.Authentication_Type.Equals("Basic", StringComparison.OrdinalIgnoreCase))
                {
                    accessToken = _tokenManager.GetValidToken(apiConfig);

                    if (string.IsNullOrWhiteSpace(accessToken) &&
                        apiConfig.Authentication_Type.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogError($"Skipping API {apiConfig.API_Name}: unable to obtain token.");
                        return;
                    }
                }

                List<RequestDataRecord> requestDataRecords;

                if (!string.IsNullOrWhiteSpace(apiConfig.StoredProcedure_Name))
                {
                    requestDataRecords = _repository.ExecuteRequestDataProcedure(
                        apiConfig.StoredProcedure_Name, apiConfig.API_Id);

                    _logger.LogInfo($"Generated {requestDataRecords.Count} request data record(s) for {apiConfig.API_Name}.");
                }
                else
                {
                    requestDataRecords = new List<RequestDataRecord>
                    {
                        new RequestDataRecord
                        {
                            Request_Data_Id = 0,
                            Parameter_Json = null,
                            Batch_Id = Guid.NewGuid()
                        }
                    };
                }

                foreach (var record in requestDataRecords)
                {
                    ProcessRequestData(apiConfig, record, accessToken);
                }

                sw.Stop();
                _logger.LogInfo($"Completed API: {apiConfig.API_Name} in {sw.ElapsedMilliseconds}ms");
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError($"Error processing API: {apiConfig.API_Name}", ex);
                _repository.LogError(
                    apiConfig.API_Id, "ApiProcessor.ProcessSingleApi",
                    ex.Message, ex.StackTrace);
            }
        }

        private void ProcessRequestData(ApiConfiguration apiConfig,
            RequestDataRecord record, string accessToken)
        {
            var sw = Stopwatch.StartNew();
            long requestLogId = 0;

            try
            {
                var requestBody = _requestBuilder.BuildRequestBody(apiConfig, record.Parameter_Json);

                var headers = new Dictionary<string, string>(apiConfig.Headers);

                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    headers["Authorization"] = $"{apiConfig.Authentication_Type} {accessToken}";
                }

                var headerJson = _requestBuilder.SerializeHeaders(headers);

                requestLogId = _repository.InsertRequestLog(
                    apiConfig.API_Id,
                    record.Request_Data_Id > 0 ? record.Request_Data_Id : (long?)null,
                    apiConfig.API_URL,
                    apiConfig.HTTP_Method,
                    headerJson,
                    requestBody,
                    record.Batch_Id
                );

                var response = _httpClientManager.SendRequest(
                    apiConfig.API_URL,
                    apiConfig.HTTP_Method,
                    requestBody,
                    headers,
                    apiConfig.Timeout_Sec
                );

                sw.Stop();

                _repository.InsertResponseLog(
                    requestLogId,
                    apiConfig.API_Id,
                    (int?)response.StatusCode,
                    response.Content,
                    response.IsSuccess,
                    response.ErrorMessage,
                    sw.ElapsedMilliseconds
                );

                if (record.Request_Data_Id > 0)
                {
                    var dataStatus = response.IsSuccess ? "Completed" : "Failed";
                    _repository.UpdateRequestDataStatus(
                        record.Request_Data_Id, dataStatus);
                }

                if (response.IsSuccess)
                {
                    _logger.LogInfo($"API call success: {apiConfig.API_Name} -> {response.StatusCode}");
                }
                else
                {
                    _logger.LogWarning($"API call failed: {apiConfig.API_Name} -> {response.StatusCode} | {response.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError($"Request execution failed for {apiConfig.API_Name}", ex);

                if (requestLogId > 0)
                {
                    _repository.InsertResponseLog(
                        requestLogId,
                        apiConfig.API_Id,
                        null,
                        null,
                        false,
                        ex.Message,
                        sw.ElapsedMilliseconds
                    );
                }

                if (record.Request_Data_Id > 0)
                {
                    _repository.UpdateRequestDataStatus(
                        record.Request_Data_Id, "Failed");
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _repository?.Dispose();
            _tokenManager?.Dispose();
            _httpClientManager?.Dispose();
            _disposed = true;
        }
    }
}
