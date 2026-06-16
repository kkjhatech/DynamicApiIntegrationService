using System;
using System.Collections.Generic;
using System.Data;
using DynamicApiIntegrationService.Models;

namespace DynamicApiIntegrationService.DataAccess
{
    public class ApiRepository : IDisposable
    {
        private readonly SqlHelper _sqlHelper;
        private bool _disposed;

        public ApiRepository()
        {
            _sqlHelper = new SqlHelper();
        }

        public ApiRepository(string connectionString)
        {
            _sqlHelper = new SqlHelper(connectionString);
        }

        public List<ApiConfiguration> GetActiveApiConfigurations()
        {
            var configs = new List<ApiConfiguration>();

            _sqlHelper.ExecuteReader(
                "usp_GetActiveApiConfigurations",
                CommandType.StoredProcedure,
                null,
                reader =>
                {
                    while (reader.Read())
                    {
                        var config = new ApiConfiguration
                        {
                            API_Id = reader.GetInt32(reader.GetOrdinal("API_Id")),
                            API_Name = reader.GetString(reader.GetOrdinal("API_Name")),
                            API_URL = reader.GetString(reader.GetOrdinal("API_URL")),
                            HTTP_Method = reader.GetString(reader.GetOrdinal("HTTP_Method")),
                            Authentication_Type = reader.GetString(reader.GetOrdinal("Authentication_Type")),
                            Username = reader.IsDBNull(reader.GetOrdinal("Username")) ? null : reader.GetString(reader.GetOrdinal("Username")),
                            Password = reader.IsDBNull(reader.GetOrdinal("Password")) ? null : reader.GetString(reader.GetOrdinal("Password")),
                            Token = reader.IsDBNull(reader.GetOrdinal("Token")) ? null : reader.GetString(reader.GetOrdinal("Token")),
                            Token_Expiry = reader.IsDBNull(reader.GetOrdinal("Token_Expiry")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("Token_Expiry")),
                            Request_Body = reader.IsDBNull(reader.GetOrdinal("Request_Body")) ? null : reader.GetString(reader.GetOrdinal("Request_Body")),
                            Header_Details = reader.IsDBNull(reader.GetOrdinal("Header_Details")) ? null : reader.GetString(reader.GetOrdinal("Header_Details")),
                            StoredProcedure_Name = reader.IsDBNull(reader.GetOrdinal("StoredProcedure_Name")) ? null : reader.GetString(reader.GetOrdinal("StoredProcedure_Name")),
                            Polling_Interval_Sec = reader.GetInt32(reader.GetOrdinal("Polling_Interval_Sec")),
                            Retry_Count = reader.GetInt32(reader.GetOrdinal("Retry_Count")),
                            Retry_Delay_Ms = reader.GetInt32(reader.GetOrdinal("Retry_Delay_Ms")),
                            Timeout_Sec = reader.GetInt32(reader.GetOrdinal("Timeout_Sec")),
                            Is_Active = reader.GetBoolean(reader.GetOrdinal("Is_Active")),
                            Created_Date = reader.GetDateTime(reader.GetOrdinal("Created_Date")),
                            Modified_Date = reader.IsDBNull(reader.GetOrdinal("Modified_Date")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("Modified_Date"))
                        };
                        config.ParseHeaders();
                        configs.Add(config);
                    }
                });

            return configs;
        }

        public AuthenticationConfig GetAuthenticationConfig(int apiId)
        {
            AuthenticationConfig config = null;

            _sqlHelper.ExecuteReader(
                "usp_GetAuthenticationConfig",
                CommandType.StoredProcedure,
                cmd => { _sqlHelper.AddParameter(cmd, "@API_Id", apiId); },
                reader =>
                {
                    if (reader.Read())
                    {
                        config = new AuthenticationConfig
                        {
                            Auth_Id = reader.GetInt32(reader.GetOrdinal("Auth_Id")),
                            API_Id = reader.GetInt32(reader.GetOrdinal("API_Id")),
                            Auth_Type = reader.GetString(reader.GetOrdinal("Auth_Type")),
                            Auth_URL = reader.IsDBNull(reader.GetOrdinal("Auth_URL")) ? null : reader.GetString(reader.GetOrdinal("Auth_URL")),
                            Auth_HTTP_Method = reader.GetString(reader.GetOrdinal("Auth_HTTP_Method")),
                            Auth_Username = reader.IsDBNull(reader.GetOrdinal("Auth_Username")) ? null : reader.GetString(reader.GetOrdinal("Auth_Username")),
                            Auth_Password = reader.IsDBNull(reader.GetOrdinal("Auth_Password")) ? null : reader.GetString(reader.GetOrdinal("Auth_Password")),
                            Auth_ClientId = reader.IsDBNull(reader.GetOrdinal("Auth_ClientId")) ? null : reader.GetString(reader.GetOrdinal("Auth_ClientId")),
                            Auth_ClientSecret = reader.IsDBNull(reader.GetOrdinal("Auth_ClientSecret")) ? null : reader.GetString(reader.GetOrdinal("Auth_ClientSecret")),
                            Auth_Scope = reader.IsDBNull(reader.GetOrdinal("Auth_Scope")) ? null : reader.GetString(reader.GetOrdinal("Auth_Scope")),
                            Auth_GrantType = reader.IsDBNull(reader.GetOrdinal("Auth_GrantType")) ? null : reader.GetString(reader.GetOrdinal("Auth_GrantType")),
                            Auth_RequestBody = reader.IsDBNull(reader.GetOrdinal("Auth_RequestBody")) ? null : reader.GetString(reader.GetOrdinal("Auth_RequestBody")),
                            Token_Field_Path = reader.GetString(reader.GetOrdinal("Token_Field_Path")),
                            Expiry_Field_Path = reader.IsDBNull(reader.GetOrdinal("Expiry_Field_Path")) ? null : reader.GetString(reader.GetOrdinal("Expiry_Field_Path")),
                            Is_Active = reader.GetBoolean(reader.GetOrdinal("Is_Active"))
                        };
                    }
                });

            return config;
        }

        public TokenCacheEntry GetValidToken(int apiId)
        {
            TokenCacheEntry token = null;

            _sqlHelper.ExecuteReader(
                "usp_GetValidToken",
                CommandType.StoredProcedure,
                cmd => { _sqlHelper.AddParameter(cmd, "@API_Id", apiId); },
                reader =>
                {
                    if (reader.Read())
                    {
                        token = new TokenCacheEntry
                        {
                            Token_Id = reader.GetInt32(reader.GetOrdinal("Token_Id")),
                            API_Id = reader.GetInt32(reader.GetOrdinal("API_Id")),
                            Access_Token = reader.GetString(reader.GetOrdinal("Access_Token")),
                            Token_Type = reader.IsDBNull(reader.GetOrdinal("Token_Type")) ? null : reader.GetString(reader.GetOrdinal("Token_Type")),
                            Expiry_Utc = reader.IsDBNull(reader.GetOrdinal("Expiry_Utc")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("Expiry_Utc")),
                            Created_Utc = reader.GetDateTime(reader.GetOrdinal("Created_Utc"))
                        };
                    }
                });

            return token;
        }

        public void SaveToken(int apiId, string accessToken, string tokenType, int? expiresIn)
        {
            _sqlHelper.ExecuteNonQuery(
                "usp_SaveToken",
                CommandType.StoredProcedure,
                cmd =>
                {
                    _sqlHelper.AddParameter(cmd, "@API_Id", apiId);
                    _sqlHelper.AddParameter(cmd, "@Access_Token", accessToken);
                    _sqlHelper.AddParameter(cmd, "@Token_Type", tokenType ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Expires_In", expiresIn ?? (object)DBNull.Value);
                });
        }

        public List<RequestDataRecord> ExecuteRequestDataProcedure(string procedureName, int apiId)
        {
            var records = new List<RequestDataRecord>();

            _sqlHelper.ExecuteReader(
                "usp_ExecuteDynamicRequestProcedure",
                CommandType.StoredProcedure,
                cmd =>
                {
                    _sqlHelper.AddParameter(cmd, "@ProcedureName", procedureName);
                    _sqlHelper.AddParameter(cmd, "@API_Id", apiId);
                },
                reader =>
                {
                    while (reader.Read())
                    {
                        records.Add(new RequestDataRecord
                        {
                            Request_Data_Id = reader.GetInt64(reader.GetOrdinal("Request_Data_Id")),
                            Parameter_Json = reader.GetString(reader.GetOrdinal("Parameter_Json")),
                            Batch_Id = reader.GetGuid(reader.GetOrdinal("Batch_Id"))
                        });
                    }
                });

            return records;
        }

        public long InsertRequestLog(int apiId, long? requestDataId,
            string requestUrl, string requestMethod, string requestHeaders,
            string requestBody, Guid? batchId)
        {
            var result = _sqlHelper.ExecuteScalar(
                "usp_InsertRequestLog",
                CommandType.StoredProcedure,
                cmd =>
                {
                    _sqlHelper.AddParameter(cmd, "@API_Id", apiId);
                    _sqlHelper.AddParameter(cmd, "@Request_Data_Id", requestDataId ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Request_Url", requestUrl);
                    _sqlHelper.AddParameter(cmd, "@Request_Method", requestMethod);
                    _sqlHelper.AddParameter(cmd, "@Request_Headers", requestHeaders ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Request_Body", requestBody ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Batch_Id", batchId ?? (object)DBNull.Value);
                });

            return Convert.ToInt64(result);
        }

        public long InsertResponseLog(long requestLogId, int apiId,
            int? httpStatusCode, string responseBody, bool isSuccess,
            string errorMessage, long? durationMs)
        {
            var result = _sqlHelper.ExecuteScalar(
                "usp_InsertResponseLog",
                CommandType.StoredProcedure,
                cmd =>
                {
                    _sqlHelper.AddParameter(cmd, "@Request_Log_Id", requestLogId);
                    _sqlHelper.AddParameter(cmd, "@API_Id", apiId);
                    _sqlHelper.AddParameter(cmd, "@HTTP_Status_Code", httpStatusCode ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Response_Body", responseBody ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Is_Success", isSuccess);
                    _sqlHelper.AddParameter(cmd, "@Error_Message", errorMessage ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Duration_Ms", durationMs ?? (object)DBNull.Value);
                });

            return Convert.ToInt64(result);
        }

        public void UpdateRequestDataStatus(long requestDataId, string status)
        {
            _sqlHelper.ExecuteNonQuery(
                "usp_UpdateRequestDataStatus",
                CommandType.StoredProcedure,
                cmd =>
                {
                    _sqlHelper.AddParameter(cmd, "@Request_Data_Id", requestDataId);
                    _sqlHelper.AddParameter(cmd, "@Status", status);
                });
        }

        public void LogError(int? apiId, string errorSource, string errorMessage, string stackTrace)
        {
            _sqlHelper.ExecuteNonQuery(
                "usp_LogError",
                CommandType.StoredProcedure,
                cmd =>
                {
                    _sqlHelper.AddParameter(cmd, "@API_Id", apiId ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Error_Source", errorSource ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Error_Message", errorMessage ?? (object)DBNull.Value);
                    _sqlHelper.AddParameter(cmd, "@Stack_Trace", stackTrace ?? (object)DBNull.Value);
                });
        }

        public void Dispose()
        {
            if (_disposed) return;
            _sqlHelper?.Dispose();
            _disposed = true;
        }
    }
}
