using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("rules/{id}/publish")]
    [RequirePermission("admin.PublishRule")]
    public async Task<IActionResult> PublishRule(int id)
    {
        try
        {
            var systemId = _systemProvider.SystemId;
            if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
            var result = await _adminService.PublishRuleAsync(id, systemId);
            if (result == null)
            {
                return NotFound("Rule not found.");
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
