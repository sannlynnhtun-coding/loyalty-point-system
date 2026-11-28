using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
namespace LoyaltySystem.Api.Features.Admin;

public interface IAdminTokenService
{
    string CreateToken(Guid userId, string username, string role, TimeSpan expiresIn);
    bool TryValidateToken(string token, out AdminTokenPayload? payload);
}
public class AdminTokenPayload
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = "";
    public string Role { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
}
public sealed class AdminTokenService : IAdminTokenService
{
    private readonly SymmetricSecurityKey _key;
    private readonly string _issuer;
    private readonly string _audience;
    public AdminTokenService(IConfiguration config, IWebHostEnvironment environment)
    {
        _issuer = config["Jwt:Issuer"] ?? "LoyaltySystem.Api";
        _audience = config["Jwt:Audience"] ?? "LoyaltySystem.Admin";
        var configured = config["Jwt:Key"];
        byte[] key;
        if (!string.IsNullOrWhiteSpace(configured)) key = System.Text.Encoding.UTF8.GetBytes(configured);
        else
        {
            var directory = config["DataProtection:KeyRingPath"] ?? "data-protection-keys";
            if (!Path.IsPathRooted(directory)) directory = Path.Combine(environment.ContentRootPath, directory);
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "admin-jwt.key");
            if (!File.Exists(path))
            {
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                stream.Write(RandomNumberGenerator.GetBytes(64));
            }
            key = File.ReadAllBytes(path);
        }
        if (key.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 bytes.");
        _key = new SymmetricSecurityKey(key);
    }
    public string CreateToken(Guid userId, string username, string role, TimeSpan expiresIn)
    {
        var token = new JwtSecurityToken(_issuer, _audience,
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Name, username), new Claim(ClaimTypes.Role, role)],
            notBefore: DateTime.UtcNow, expires: DateTime.UtcNow.Add(expiresIn),
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    public bool TryValidateToken(string token, out AdminTokenPayload? payload)
    {
        payload = null;
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters {
                ValidateIssuerSigningKey = true, IssuerSigningKey = _key,
                ValidateIssuer = true, ValidIssuer = _issuer, ValidateAudience = true, ValidAudience = _audience,
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero, ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            }, out var validated);
            if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return false;
            payload = new AdminTokenPayload { UserId = id, Username = principal.Identity?.Name ?? "", Role = principal.FindFirstValue(ClaimTypes.Role) ?? "", ExpiresAtUtc = validated.ValidTo };
            return true;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException) { return false; }
    }
}
