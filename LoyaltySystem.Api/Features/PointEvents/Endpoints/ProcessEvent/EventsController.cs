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
    public async Task<IActionResult> ProcessEvent([FromBody] EventProcessRequest req, CancellationToken cancellationToken)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        var result = await _eventService.ProcessEventAsync(systemId, req, cancellationToken);
        if (result.Error is { } error)
            return BadRequest(new { Error = error.Message });

        return Ok(new { CurrentBalance = result.Value });
    }
}
