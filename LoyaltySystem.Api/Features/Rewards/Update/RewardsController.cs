using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardsController
{
    [HttpPut("{id}")]
    [RequirePermission("rewards.UpdateReward")]
    public async Task<IActionResult> UpdateReward(Guid id, [FromBody] UpdateRewardDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.PointCost <= 0)
            return BadRequest("Invalid reward data.");

        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var success = await _rewardService.UpdateRewardAsync(id, systemId, dto);
        if (!success) return NotFound();

        return NoContent();
    }
}
