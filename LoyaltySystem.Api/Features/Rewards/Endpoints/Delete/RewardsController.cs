using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardsController
{
    [HttpDelete("{id}")]
    [RequirePermission("rewards.DeleteReward")]
    public async Task<IActionResult> DeleteReward(Guid id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var success = await _rewardService.DeleteRewardAsync(id, systemId);
        if (!success) return NotFound();

        return NoContent();
    }
}
