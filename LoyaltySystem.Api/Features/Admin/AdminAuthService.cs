using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public interface IAdminAuthService
{
    Task<AdminSessionDto?> LoginAsync(AdminLoginRequest request);
    Task<AdminMeResponse?> MeAsync(string token);
}

public class AdminAuthService : IAdminAuthService
{
    private const string BootstrapHashMarker = "BOOTSTRAP_RESET_REQUIRED";
    private const string BootstrapPassword = "Admin@12345!";

    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasher<AdminUser> _passwordHasher;
    private readonly IAdminTokenService _tokenService;

    public AdminAuthService(
        AppDbContext dbContext,
        IPasswordHasher<AdminUser> passwordHasher,
        IAdminTokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AdminSessionDto?> LoginAsync(AdminLoginRequest request)
    {
        var normalizedUsername = request.Username.Trim();
        if (string.IsNullOrWhiteSpace(normalizedUsername) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var user = await _dbContext.AdminUsers
            .FirstOrDefaultAsync(x => x.Username == normalizedUsername && x.IsActive);

        if (user == null || !AdminRoles.IsValid(user.Role))
        {
            return null;
        }

        var isValid = await VerifyPasswordAsync(user, request.Password);
        if (!isValid)
        {
            return null;
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        var token = _tokenService.CreateToken(user.Id, user.Username, user.Role, TimeSpan.FromHours(8));

        return new AdminSessionDto
        {
            UserId = user.Id,
            Username = user.Username,
            Role = user.Role,
            Token = token,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(8)
        };
    }

    public Task<AdminMeResponse?> MeAsync(string token)
    {
        if (!_tokenService.TryValidateToken(token, out var payload) || payload == null)
        {
            return Task.FromResult<AdminMeResponse?>(null);
        }

        return Task.FromResult<AdminMeResponse?>(new AdminMeResponse
        {
            UserId = payload.UserId,
            Username = payload.Username,
            Role = payload.Role
        });
    }

    private async Task<bool> VerifyPasswordAsync(AdminUser user, string inputPassword)
    {
        if (string.Equals(user.PasswordHash, BootstrapHashMarker, StringComparison.Ordinal))
        {
            if (!string.Equals(inputPassword, BootstrapPassword, StringComparison.Ordinal))
            {
                return false;
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, inputPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, inputPassword);
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, inputPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        return result == PasswordVerificationResult.Success;
    }
}
