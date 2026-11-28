using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("systems/{systemId}/rotate-api-key")]
    [RequirePermission("admin.RotateApiKey")]
    public async Task<IActionResult> RotateApiKey(string systemId)
    {
        var result = await _adminService.RotateApiKeyAsync(systemId);
        if (result == null)
        {
            return NotFound("System not found.");
        }

        return Ok(result);
    }
}
