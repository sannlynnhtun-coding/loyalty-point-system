using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("stats")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetDashboardStats()
    {
        var systemId = _systemProvider.SystemId;
        var stats = await _adminService.GetDashboardStatsAsync(systemId);
        return Ok(stats);
    }
}
