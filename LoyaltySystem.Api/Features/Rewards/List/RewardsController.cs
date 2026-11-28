using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardsController
{
    [HttpGet]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetRewards([FromQuery] RewardSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _rewardService.GetRewardsAsync(filter);
        return Ok(result);
    }
}
