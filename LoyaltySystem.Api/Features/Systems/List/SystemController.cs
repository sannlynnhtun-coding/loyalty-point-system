using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemController
{
    [HttpGet]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetSystems()
    {
        var systems = await _systemService.GetSystemsAsync();
        if (!AdminRoles.HasRequiredRole(_principalAccessor.Current?.Role ?? string.Empty, AdminRoles.Admin))
        {
            foreach (var system in systems)
            {
                system.ApiKey = null;
                system.Password = null;
            }
        }

        return Ok(systems);
    }

    [HttpGet("paged")]
    [RequireAdminRole(AdminRoles.Admin)]
    public async Task<IActionResult> GetSystemsPaged([FromQuery] SystemSearchFilterDto filter)
    {
        var result = await _systemService.GetSystemsPagedAsync(filter);
        return Ok(result);
    }
}
