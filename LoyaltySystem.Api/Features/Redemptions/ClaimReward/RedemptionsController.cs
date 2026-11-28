using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Redemptions;

[ApiController]
[Route("api/v1/redemption")]
public class RedemptionsController : ControllerBase
{
    private readonly IRedemptionService _redemptionService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public RedemptionsController(IRedemptionService redemptionService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _redemptionService = redemptionService;
        _systemProvider = systemProvider;
    }

    [HttpPost("claim")]
    public async Task<IActionResult> ClaimReward([FromBody] RedemptionClaimRequest req)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        try
        {
            var success = await _redemptionService.ClaimRewardAsync(systemId, req.ExternalUserId, req.RewardId, req.Notes);
            return Ok(new { Success = success });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }
}
