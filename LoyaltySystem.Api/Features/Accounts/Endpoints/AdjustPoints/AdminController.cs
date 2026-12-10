using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("points/adjust")]
    [RequirePermission("admin.AdjustPoints")]
    public async Task<IActionResult> AdjustPoints([FromServices] LoyaltySystem.Api.Features.Accounts.IAccountService featureService, [FromBody] PointAdjustmentRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            request.SystemId ??= _systemProvider.SystemId;
            var result = await featureService.AdjustPointsAsync(request, actor, _systemProvider.SystemId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
