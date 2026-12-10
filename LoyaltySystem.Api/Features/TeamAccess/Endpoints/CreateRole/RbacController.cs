using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LoyaltySystem.Api.Features.Admin;

public partial class RbacController
{
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest request)
    {
        var name = request.Name.Trim();
        if (name.Length == 0 || name.Length > 20) return BadRequest("Role name must contain 1 to 20 characters.");
        if (await db.AdminRoles.AnyAsync(r => r.Name == name)) return Conflict("Role already exists.");
        db.AdminRoles.Add(new AdminRole { Name = name });
        await db.SaveChangesAsync();
        return Ok(new { Name = name });
    }
}
