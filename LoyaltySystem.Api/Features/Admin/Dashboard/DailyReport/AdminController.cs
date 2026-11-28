using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("reports/daily")]
    [RequirePermission("admin.GetDailyReport")]
    public async Task<IActionResult> GetDailyReport([FromQuery] DateTime? date = null)
    {
        var report = await _adminService.GetDailyReportAsync(date, _systemProvider.SystemId, lowStockThreshold: 5);
        return Ok(report);
    }
}
