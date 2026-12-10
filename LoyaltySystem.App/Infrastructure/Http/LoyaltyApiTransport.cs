using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Infrastructure.Http;

public sealed class LoyaltyApiTransport(HttpClient http, IHttpContextAccessor httpContextAccessor)
{
    public HttpClient Http => http;

    public HttpRequestMessage CreateRequest(HttpMethod method, string requestUri, bool admin = false, string? systemId = null, string? apiKey = null)
    {
        var request = new HttpRequestMessage(method, requestUri);

        if (!string.IsNullOrWhiteSpace(systemId))
        {
            request.Headers.Add("x-system-id", systemId);
        }

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Add("x-api-key", apiKey);
        }

        if (admin)
        {
            var token = httpContextAccessor.HttpContext?.User?.FindFirst("admin_token")?.Value;
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
        }

        return request;
    }


    public static async Task EnsureSuccessAsync(HttpResponseMessage response, string fallbackMessage)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = await ReadErrorMessageAsync(response, fallbackMessage);
        throw new InvalidOperationException(message);
    }


    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, string fallbackMessage)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(content))
        {
            return fallbackMessage;
        }

        return content.Trim().Trim('"');
    }

}
