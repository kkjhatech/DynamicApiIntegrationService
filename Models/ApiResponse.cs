using System;
using System.Net;

namespace DynamicApiIntegrationService.Models
{
    public class ApiResponse
    {
        public bool IsSuccess { get; set; }
        public HttpStatusCode? StatusCode { get; set; }
        public string Content { get; set; }
        public string ErrorMessage { get; set; }
        public long DurationMs { get; set; }
        public DateTime RequestedAt { get; set; }
        public DateTime RespondedAt { get; set; }

        public bool IsHttpSuccess =>
            StatusCode.HasValue && (int)StatusCode.Value >= 200 && (int)StatusCode.Value < 300;
    }
}
