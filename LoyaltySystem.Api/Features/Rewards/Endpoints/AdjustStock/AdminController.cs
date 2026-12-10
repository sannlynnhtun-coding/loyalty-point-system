using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("rewards/{id:guid}/stock-adjustments")]
    [RequirePermission("admin.AdjustRewardStock")]
    public async Task<IActionResult> AdjustRewardStock([FromServices] LoyaltySystem.Api.Features.Rewards.IRewardService featureService, Guid id, [FromBody] RewardStockAdjustmentRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            var result = await featureService.AdjustRewardStockAsync(id, request, actor, _systemProvider.SystemId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
