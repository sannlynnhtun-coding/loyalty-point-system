using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("stats")]
    [RequirePermission("admin.GetDashboardStats")]
    public async Task<IActionResult> GetDashboardStats([FromServices] IDashboardQueryService featureService)
    {
        var systemId = _systemProvider.SystemId;
        var stats = await featureService.GetDashboardStatsAsync(systemId);
        return Ok(stats);
    }
}
