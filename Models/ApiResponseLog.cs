using System;

namespace DynamicApiIntegrationService.Models
{
    public class ApiResponseLog
    {
        public long Response_Log_Id { get; set; }
        public long Request_Log_Id { get; set; }
        public int API_Id { get; set; }
        public int? HTTP_Status_Code { get; set; }
        public string Response_Body { get; set; }
        public bool Is_Success { get; set; }
        public string Error_Message { get; set; }
        public DateTime Response_Time { get; set; }
        public long? Duration_Ms { get; set; }
    }
}
