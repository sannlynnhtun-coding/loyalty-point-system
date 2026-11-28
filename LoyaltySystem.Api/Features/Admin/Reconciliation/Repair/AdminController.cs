using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("reconcile/repair")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> RepairBalances([FromQuery] string? systemId = null)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair: true);
        return Ok(result);
    }
}
