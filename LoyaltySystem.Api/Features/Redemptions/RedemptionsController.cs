using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Redemptions;

[ApiController]
[Route("api/v1/redemption")]
public class RedemptionsController : ControllerBase
{
    private readonly IRedemptionService _redemptionService;

    public RedemptionsController(IRedemptionService redemptionService)
    {
        _redemptionService = redemptionService;
    }

    [HttpPost("claim")]
    public async Task<IActionResult> ClaimReward([FromBody] RedemptionClaimRequest req, [FromHeader(Name = "x-system-id")] string systemId)
    {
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
