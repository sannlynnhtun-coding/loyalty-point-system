using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("redemptions/history")]
    [RequirePermission("admin.GetRedemptionHistory")]
    public async Task<IActionResult> GetRedemptionHistory([FromServices] LoyaltySystem.Api.Features.Redemptions.IRedemptionService featureService, [FromQuery] RedemptionSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await featureService.GetRedemptionHistoryAsync(filter);
        return Ok(result);
    }
}
