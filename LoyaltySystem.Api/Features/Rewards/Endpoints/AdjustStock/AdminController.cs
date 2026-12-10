using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("rewards/{id:guid}/stock-adjustments")]
    [RequirePermission("admin.AdjustRewardStock")]
    public async Task<IActionResult> AdjustRewardStock(Guid id, [FromBody] RewardStockAdjustmentRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            var result = await _adminService.AdjustRewardStockAsync(id, request, actor, _systemProvider.SystemId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
