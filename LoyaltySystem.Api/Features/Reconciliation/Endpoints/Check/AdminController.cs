using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("reconcile/check")]
    [RequirePermission("admin.CheckBalances")]
    public async Task<IActionResult> CheckBalances([FromQuery] string? systemId = null)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair: false);
        return Ok(result);
    }
}
