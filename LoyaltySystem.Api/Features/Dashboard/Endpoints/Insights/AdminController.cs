using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("dashboard/insights")]
    [RequirePermission("admin.GetDashboardInsights")]
    public async Task<IActionResult> GetDashboardInsights([FromServices] IDashboardQueryService featureService, [FromQuery] int days = 7)
    {
        var systemId = _systemProvider.SystemId;
        var insights = await featureService.GetDashboardInsightsAsync(systemId, days);
        return Ok(insights);
    }
}
