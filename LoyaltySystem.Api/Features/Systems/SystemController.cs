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

        return CreatedAtAction(nameof(GetSystems), new { id = newSystem.SystemId }, newSystem);
    }
}
