using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DynamicApiIntegrationService.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DynamicApiIntegrationService.Business
{
    public class RequestBuilder
    {
        public string BuildRequestBody(ApiConfiguration apiConfig, string parameterJson)
        {
            if (string.IsNullOrWhiteSpace(apiConfig.Request_Body))
            {
                return parameterJson;
            }

            var bodyTemplate = apiConfig.Request_Body;

            if (!string.IsNullOrWhiteSpace(parameterJson))
            {
                try
                {
                    var parameters = JObject.Parse(parameterJson);
                    bodyTemplate = ReplacePlaceholders(bodyTemplate, parameters);
                }
                catch (JsonException)
                {
                    bodyTemplate = ReplacePlaceholdersFromFlatJson(bodyTemplate, parameterJson);
                }
            }

            try
            {
                var jsonObject = JObject.Parse(bodyTemplate);
                return JsonConvert.SerializeObject(jsonObject, Formatting.None);
            }
            catch (JsonException)
            {
                return bodyTemplate;
            }
        }

        private string ReplacePlaceholders(string template, JObject parameters)
        {
            var result = template;

            var placeholders = Regex.Matches(template, @"\{(\w+)\}");
            foreach (Match match in placeholders)
            {
                var key = match.Groups[1].Value;
                if (parameters.TryGetValue(key, out var token))
                {
                    result = result.Replace($"{{{key}}}", token.ToString());
                }
            }

            return result;
        }

        private string ReplacePlaceholdersFromFlatJson(string template, string parameterJson)
        {
            try
            {
                var flatDict = JsonConvert.DeserializeObject<Dictionary<string, object>>(parameterJson);
                if (flatDict == null) return template;

                var result = template;
                foreach (var kvp in flatDict)
                {
                    result = result.Replace($"{{{kvp.Key}}}", kvp.Value?.ToString() ?? "");
                }
                return result;
            }
            catch
            {
                return template;
            }
        }

        public string SerializeHeaders(Dictionary<string, string> headers)
        {
            if (headers == null || headers.Count == 0) return null;
            return JsonConvert.SerializeObject(headers, Formatting.None);
        }
    }
}
