using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPut("redemptions/{id}/status")]
    [RequirePermission("admin.UpdateRedemptionStatus")]
    public async Task<IActionResult> UpdateRedemptionStatus(Guid id, [FromBody] UpdateRedemptionStatusRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            var systemId = _systemProvider.SystemId;
            if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
            var success = await _adminService.UpdateRedemptionStatusAsync(
                id,
                systemId,
                request.Status,
                actor.Username,
                request.StaffNote,
                request.Reason);

            if (!success)
            {
                return NotFound("Reward claim not found.");
            }
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok();
    }
}
