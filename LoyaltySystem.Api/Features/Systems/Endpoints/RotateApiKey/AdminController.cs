using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("systems/{systemId}/rotate-api-key")]
    [RequirePermission("admin.RotateApiKey")]
    public async Task<IActionResult> RotateApiKey([FromServices] LoyaltySystem.Api.Features.Systems.ISystemService featureService, string systemId)
    {
        var result = await featureService.RotateApiKeyAsync(systemId);
        if (result == null)
        {
            return NotFound("System not found.");
        }

        return Ok(result);
    }
}
