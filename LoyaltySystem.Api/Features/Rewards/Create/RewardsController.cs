using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardsController
{
    [HttpPost]
    [RequirePermission("rewards.CreateReward")]
    public async Task<IActionResult> CreateReward([FromBody] CreateRewardDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        if (string.IsNullOrWhiteSpace(dto.Name) || dto.PointCost <= 0)
            return BadRequest("Invalid reward data.");

        var reward = await _rewardService.CreateRewardAsync(systemId, dto);
        return CreatedAtAction(nameof(GetRewardById), new { id = reward.Id }, reward);
    }
}
