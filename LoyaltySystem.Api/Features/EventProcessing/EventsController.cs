using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.EventProcessing;

[ApiController]
[Route("api/v1/events")]
public class EventsController : ControllerBase
{
    private readonly ILoyaltyEventService _eventService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public EventsController(ILoyaltyEventService eventService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _eventService = eventService;
        _systemProvider = systemProvider;
    }

    [HttpPost("process")]
    public async Task<IActionResult> ProcessEvent([FromBody] EventProcessRequest req)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        try
        {
            var newBalance = await _eventService.ProcessEventAsync(systemId, req);
            return Ok(new { CurrentBalance = newBalance });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }
}
