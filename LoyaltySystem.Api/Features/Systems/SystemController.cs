using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Systems;

[ApiController]
[Route("api/v1/systems")]
public class SystemController : ControllerBase
{
    private readonly ISystemService _systemService;

    public SystemController(ISystemService systemService)
    {
        _systemService = systemService;
    }

    [HttpGet]
    public async Task<IActionResult> GetSystems()
    {
        var systems = await _systemService.GetSystemsAsync();
        return Ok(systems);
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetSystemsPaged([FromQuery] SystemSearchFilterDto filter)
    {
        var result = await _systemService.GetSystemsPagedAsync(filter);
        return Ok(result);
    }

    [HttpPost]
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
