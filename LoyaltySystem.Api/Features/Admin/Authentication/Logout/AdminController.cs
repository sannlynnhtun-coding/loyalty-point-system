using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("auth/logout")]
    [RequireAdminRole(AdminRoles.Staff)]
    public IActionResult Logout()
    {
        return Ok(new { success = true });
    }
}
