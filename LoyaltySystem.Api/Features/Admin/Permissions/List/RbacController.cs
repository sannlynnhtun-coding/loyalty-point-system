using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LoyaltySystem.Api.Features.Admin;

public partial class RbacController
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(new {
        Roles = await db.AdminRoles.AsNoTracking().ToListAsync(),
        Permissions = await db.AdminPermissions.AsNoTracking().ToListAsync(),
        Grants = await db.AdminRolePermissions.AsNoTracking().ToListAsync(),
        Users = await db.AdminUsers.Select(u => new { u.Id, u.Username, u.Role, u.IsActive }).ToListAsync()
    });
}
