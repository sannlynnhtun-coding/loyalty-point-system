using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class AuthenticationApiClient(LoyaltyApiTransport transport)
{

    public async Task<AdminSessionDto?> LoginAdminAsync(AdminLoginRequest request)
    {
        var response = await transport.Http.PostAsJsonAsync("api/v1/admin/auth/login", request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AdminSessionDto>();
    }


    public async Task<AdminMeResponse?> GetAdminMeAsync(string? token = null)
    {
        var request = transport.CreateRequest(HttpMethod.Get, "api/v1/admin/auth/me", admin: true);
        if (token != null) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AdminMeResponse>();
    }


    public async Task LogoutAdminAsync()
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/admin/auth/logout", admin: true);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to log out.");
    }

}
