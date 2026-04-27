using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Rewards;

[ApiController]
[Route("api/v1/rewards")]
public class RewardsController : ControllerBase
{
    private readonly IRewardService _rewardService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public RewardsController(IRewardService rewardService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _rewardService = rewardService;
        _systemProvider = systemProvider;
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActiveRewards()
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var rewards = await _rewardService.GetActiveRewardsAsync(systemId);
        return Ok(rewards);
    }

    [HttpGet]
    public async Task<IActionResult> GetRewards([FromQuery] RewardSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _rewardService.GetRewardsAsync(filter);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetRewardById(Guid id)
    {
        var reward = await _rewardService.GetRewardByIdAsync(id);
        if (reward == null) return NotFound();
        return Ok(reward);
    }

    [HttpPost]
    public async Task<IActionResult> CreateReward([FromBody] CreateRewardDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        if (string.IsNullOrWhiteSpace(dto.Name) || dto.PointCost <= 0)
            return BadRequest("Invalid reward data.");

        var reward = await _rewardService.CreateRewardAsync(systemId, dto);
        return CreatedAtAction(nameof(GetRewardById), new { id = reward.Id }, reward);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateReward(Guid id, [FromBody] UpdateRewardDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.PointCost <= 0)
            return BadRequest("Invalid reward data.");

        var success = await _rewardService.UpdateRewardAsync(id, dto);
        if (!success) return NotFound();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteReward(Guid id)
    {
        var success = await _rewardService.DeleteRewardAsync(id);
        if (!success) return NotFound();

        return NoContent();
    }
}
