using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardsController
{
    [HttpGet("{id}")]
    [RequirePermission("rewards.GetRewardById")]
    public async Task<IActionResult> GetRewardById(Guid id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var reward = await _rewardService.GetRewardByIdAsync(id, systemId);
        if (reward == null) return NotFound();
        return Ok(reward);
    }
}
