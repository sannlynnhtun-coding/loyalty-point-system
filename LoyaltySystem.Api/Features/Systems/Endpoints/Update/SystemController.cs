using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemController
{
    [HttpPut("{systemId}")]
    [RequirePermission("systems.UpdateSystem")]
    public async Task<IActionResult> UpdateSystem(string systemId, [FromBody] UpdateSystemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return BadRequest("DisplayName is required.");
        }

        var updated = await _systemService.UpdateSystemAsync(systemId, request);
        if (!updated)
        {
            return NotFound($"System with ID '{systemId}' not found.");
        }
        return NoContent();
    }
}
