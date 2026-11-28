using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminAuthService
{
    public async Task<AdminMeResponse?> MeAsync(string token)
    {
        if (!_tokenService.TryValidateToken(token, out var payload) || payload == null) return null;
        var user = await _dbContext.AdminUsers.FirstOrDefaultAsync(u => u.Id == payload.UserId && u.IsActive);
        if (user == null || !await _dbContext.AdminRoles.AnyAsync(r => r.Name == user.Role)) return null;
        return new AdminMeResponse {
            UserId = user.Id, Username = user.Username, Role = user.Role,
            Permissions = await _dbContext.AdminRolePermissions.Where(p => p.RoleName == user.Role).Select(p => p.PermissionName).ToListAsync()
        };
    }
}
