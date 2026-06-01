using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace LoyaltySystem.Api.Features.Admin;

public interface IAdminTokenService
{
    string CreateToken(Guid userId, string username, string role, TimeSpan expiresIn);
    bool TryValidateToken(string token, out AdminTokenPayload? payload);
}

public class AdminTokenPayload
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
}

public class AdminTokenService : IAdminTokenService
{
    private const string ProtectorPurpose = "LoyaltySystem.AdminToken.v1";
    private readonly IDataProtector _protector;

    public AdminTokenService(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
    }

    public string CreateToken(Guid userId, string username, string role, TimeSpan expiresIn)
    {
        var payload = new AdminTokenPayload
        {
            UserId = userId,
            Username = username,
            Role = role,
            ExpiresAtUtc = DateTime.UtcNow.Add(expiresIn)
        };

        var raw = JsonSerializer.Serialize(payload);
        return _protector.Protect(raw);
    }

    public bool TryValidateToken(string token, out AdminTokenPayload? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            var json = _protector.Unprotect(token);
            payload = JsonSerializer.Deserialize<AdminTokenPayload>(json);
            if (payload == null)
            {
                return false;
            }

            if (payload.ExpiresAtUtc <= DateTime.UtcNow)
            {
                return false;
            }

            if (!AdminRoles.IsValid(payload.Role))
            {
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
