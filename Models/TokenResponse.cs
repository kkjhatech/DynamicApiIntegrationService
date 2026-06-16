using System;

namespace DynamicApiIntegrationService.Models
{
    public class TokenResponse
    {
        public string AccessToken { get; set; }
        public string TokenType { get; set; }
        public int? ExpiresIn { get; set; }
        public string Scope { get; set; }
        public DateTime? ExpiryUtc { get; set; }

        public bool IsExpired
        {
            get
            {
                if (!ExpiryUtc.HasValue) return false;
                return DateTime.UtcNow >= ExpiryUtc.Value;
            }
        }

        public bool IsValid => !string.IsNullOrWhiteSpace(AccessToken) && !IsExpired;
    }

    public class TokenCacheEntry
    {
        public int Token_Id { get; set; }
        public int API_Id { get; set; }
        public string Access_Token { get; set; }
        public string Token_Type { get; set; }
        public DateTime? Expiry_Utc { get; set; }
        public DateTime Created_Utc { get; set; }
        public bool Is_Active { get; set; }
    }
}
