using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemController
{
    [HttpPost]
    [RequireAdminRole(AdminRoles.Admin)]
    public async Task<IActionResult> CreateSystem([FromBody] CreateSystemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SystemId) || string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return BadRequest("SystemId and DisplayName are required.");
        }

        var newSystem = await _systemService.CreateSystemAsync(request);
        if (newSystem == null)
        {
            return Conflict($"System with ID '{request.SystemId}' already exists.");
        }
        return Ok(newSystem);
    }
}
