using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpDelete("rules/{id}")]
    [RequirePermission("admin.DeleteRule")]
    public async Task<IActionResult> DeleteRule([FromServices] IPointRuleService featureService, int id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
        var success = await featureService.DeleteRuleAsync(id, systemId);
        if (!success)
        {
            return NotFound("Rule not found.");
        }

        return Ok();
    }
}
