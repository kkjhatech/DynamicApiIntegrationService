using System;
using System.Collections.Generic;

namespace DynamicApiIntegrationService.Models
{
    public class ApiConfiguration
    {
        public int API_Id { get; set; }
        public string API_Name { get; set; }
        public string API_URL { get; set; }
        public string HTTP_Method { get; set; }
        public string Authentication_Type { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Token { get; set; }
        public DateTime? Token_Expiry { get; set; }
        public string Request_Body { get; set; }
        public string Header_Details { get; set; }
        public string StoredProcedure_Name { get; set; }
        public int Polling_Interval_Sec { get; set; }
        public int Retry_Count { get; set; }
        public int Retry_Delay_Ms { get; set; }
        public int Timeout_Sec { get; set; }
        public bool Is_Active { get; set; }
        public DateTime Created_Date { get; set; }
        public DateTime? Modified_Date { get; set; }

        public Dictionary<string, string> Headers { get; set; } = new Dictionary<string, string>();

        public void ParseHeaders()
        {
            if (string.IsNullOrWhiteSpace(Header_Details)) return;

            try
            {
                var parsed = Newtonsoft.Json.JsonConvert
                    .DeserializeObject<Dictionary<string, string>>(Header_Details);
                if (parsed != null)
                {
                    Headers = parsed;
                }
            }
            catch
            {
                Headers = new Dictionary<string, string>();
            }
        }
    }

    public class AuthenticationConfig
    {
        public int Auth_Id { get; set; }
        public int API_Id { get; set; }
        public string Auth_Type { get; set; }
        public string Auth_URL { get; set; }
        public string Auth_HTTP_Method { get; set; }
        public string Auth_Username { get; set; }
        public string Auth_Password { get; set; }
        public string Auth_ClientId { get; set; }
        public string Auth_ClientSecret { get; set; }
        public string Auth_Scope { get; set; }
        public string Auth_GrantType { get; set; }
        public string Auth_RequestBody { get; set; }
        public string Token_Field_Path { get; set; }
        public string Expiry_Field_Path { get; set; }
        public bool Is_Active { get; set; }
    }

    public class RequestDataRecord
    {
        public long Request_Data_Id { get; set; }
        public int API_Id { get; set; }
        public string Parameter_Json { get; set; }
        public Guid Batch_Id { get; set; }
        public string Status { get; set; }
        public DateTime Created_Date { get; set; }
    }
}
