using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Rewards;

[ApiController]
[Route("api/v1/rewards")]
public class RewardsController : ControllerBase
{
    private readonly IRewardService _rewardService;

    public RewardsController(IRewardService rewardService)
    {
        _rewardService = rewardService;
    }

    [HttpGet("{systemId}")]
    public async Task<IActionResult> GetRewards(string systemId)
    {
        var rewards = await _rewardService.GetActiveRewardsAsync(systemId);
        return Ok(rewards);
    }
}
