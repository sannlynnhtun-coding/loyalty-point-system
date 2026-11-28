using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardsController
{
    [HttpGet("active")]
    public async Task<IActionResult> GetActiveRewards()
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var rewards = await _rewardService.GetActiveRewardsAsync(systemId);
        return Ok(rewards);
    }
}
