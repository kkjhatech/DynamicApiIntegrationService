using System;

namespace DynamicApiIntegrationService.Models
{
    public class ApiRequestLog
    {
        public long Request_Log_Id { get; set; }
        public int API_Id { get; set; }
        public long? Request_Data_Id { get; set; }
        public string Request_Url { get; set; }
        public string Request_Method { get; set; }
        public string Request_Headers { get; set; }
        public string Request_Body { get; set; }
        public DateTime Request_Time { get; set; }
        public Guid? Batch_Id { get; set; }
    }
}
