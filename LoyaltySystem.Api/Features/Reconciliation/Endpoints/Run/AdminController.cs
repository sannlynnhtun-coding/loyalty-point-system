using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("reconcile")]
    [RequirePermission("admin.RunReconciliation")]
    public async Task<IActionResult> RunReconciliation([FromServices] IReconciliationService featureService, [FromQuery] string? systemId, [FromQuery] bool autoRepair = false)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await featureService.RunReconciliationAsync(systemId, autoRepair);
        return Ok(result);
    }
}
