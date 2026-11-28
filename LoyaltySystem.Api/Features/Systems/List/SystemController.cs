using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemController
{
    [HttpGet]
    [RequirePermission("systems.GetSystems")]
    public async Task<IActionResult> GetSystems()
    {
        var systems = await _systemService.GetSystemsAsync();
        if (!(_principalAccessor.Current?.Permissions.Contains("systems.ViewCredentials") ?? false))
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
    [RequirePermission("systems.GetSystemsPaged")]
    public async Task<IActionResult> GetSystemsPaged([FromQuery] SystemSearchFilterDto filter)
    {
        var result = await _systemService.GetSystemsPagedAsync(filter);
        if (!(_principalAccessor.Current?.Permissions.Contains("systems.ViewCredentials") ?? false))
        {
            foreach (var system in result.Items) { system.ApiKey = null; system.Password = null; }
        }
        return Ok(result);
    }
}
