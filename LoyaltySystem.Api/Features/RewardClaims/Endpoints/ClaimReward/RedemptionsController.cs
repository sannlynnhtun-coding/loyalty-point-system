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
    public async Task<IActionResult> ClaimReward([FromBody] RedemptionClaimRequest req, CancellationToken cancellationToken)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        var result = await _redemptionService.ClaimRewardAsync(systemId, req, cancellationToken);
        if (result.Error is { } error)
        {
            if (error.Code == "reference_conflict")
                return Conflict(new { Error = error.Message });

            return BadRequest(new { Error = error.Message });
        }

        return Ok(new { Success = result.Value });
    }
}
