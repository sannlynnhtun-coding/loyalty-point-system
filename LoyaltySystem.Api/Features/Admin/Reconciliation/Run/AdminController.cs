using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("reconcile")]
    [RequirePermission("admin.RunReconciliation")]
    public async Task<IActionResult> RunReconciliation([FromQuery] string? systemId, [FromQuery] bool autoRepair = false)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair);
        return Ok(result);
    }
}
