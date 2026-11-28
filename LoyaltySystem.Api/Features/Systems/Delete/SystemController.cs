using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemController
{
    [HttpDelete("{systemId}")]
    [RequirePermission("systems.DeleteSystem")]
    public async Task<IActionResult> DeleteSystem(string systemId)
    {
        var deleted = await _systemService.DeleteSystemAsync(systemId);
        if (!deleted)
        {
            return NotFound($"System with ID '{systemId}' not found.");
        }
        return NoContent();
    }
}
