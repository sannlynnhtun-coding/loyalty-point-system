using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public interface IAdminAuthService
{
    Task<AdminSessionDto?> LoginAsync(AdminLoginRequest request);
    Task<AdminMeResponse?> MeAsync(string token);
}

public partial class AdminAuthService : IAdminAuthService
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
}
