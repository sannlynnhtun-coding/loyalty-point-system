using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("reconcile/check")]
    [RequirePermission("admin.CheckBalances")]
    public async Task<IActionResult> CheckBalances([FromServices] IReconciliationService featureService, [FromQuery] string? systemId = null)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await featureService.RunReconciliationAsync(systemId, autoRepair: false);
        return Ok(result);
    }
}
