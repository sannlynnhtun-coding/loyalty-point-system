using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminAuthService
{
    public async Task<AdminSessionDto?> LoginAsync(AdminLoginRequest request)
    {
        var normalizedUsername = request.Username.Trim();
        if (string.IsNullOrWhiteSpace(normalizedUsername) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var user = await _dbContext.AdminUsers
            .FirstOrDefaultAsync(x => x.Username == normalizedUsername && x.IsActive);

        if (user == null || !await _dbContext.AdminRoles.AnyAsync(r => r.Name == user.Role))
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
            Permissions = await _dbContext.AdminRolePermissions.Where(p => p.RoleName == user.Role).Select(p => p.PermissionName).ToListAsync(),
            Token = token,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(8)
        };
    }
}
