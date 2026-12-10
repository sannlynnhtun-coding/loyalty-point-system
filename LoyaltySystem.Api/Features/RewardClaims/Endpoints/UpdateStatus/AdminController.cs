using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPut("redemptions/{id}/status")]
    [RequirePermission("admin.UpdateRedemptionStatus")]
    public async Task<IActionResult> UpdateRedemptionStatus([FromServices] LoyaltySystem.Api.Features.Redemptions.IRedemptionService featureService,
        Guid id,
        [FromBody] UpdateRedemptionStatusRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetCurrentActor();
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId))
            return BadRequest("x-system-id header is required.");

        var result = await featureService.UpdateRedemptionStatusAsync(
            id,
            systemId,
            request.Status,
            actor.Username,
            request.StaffNote,
            request.Reason,
            cancellationToken);

        if (result.Error is { } error)
        {
            if (error.Code == "claim_missing")
                return NotFound(error.Message);

            return BadRequest(error.Message);
        }

        return Ok();
    }
}
