using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

[ApiController]
[Route("api/v1/systems")]
public class SystemController : ControllerBase
{
    private readonly ISystemService _systemService;
    private readonly IAdminPrincipalAccessor _principalAccessor;

    public SystemController(ISystemService systemService, IAdminPrincipalAccessor principalAccessor)
    {
        _systemService = systemService;
        _principalAccessor = principalAccessor;
    }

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

    [HttpPut("{systemId}")]
    [RequireAdminRole(AdminRoles.Admin)]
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

    [HttpDelete("{systemId}")]
    [RequireAdminRole(AdminRoles.Admin)]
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
