using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.EventProcessing;

[ApiController]
[Route("api/v1/events")]
public class EventsController : ControllerBase
{
    private readonly ILoyaltyEventService _eventService;

    public EventsController(ILoyaltyEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpPost("process")]
    public async Task<IActionResult> ProcessEvent([FromBody] EventProcessRequest req, [FromHeader(Name = "x-system-id")] string systemId)
    {
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        try
        {
            var newBalance = await _eventService.ProcessEventAsync(systemId, req.ExternalUserId, req.EventKey, req.EventValue, req.ReferenceId, req.Description);
            return Ok(new { CurrentBalance = newBalance });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }
}
