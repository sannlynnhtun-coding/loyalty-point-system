using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("ledger/search")]
    [RequirePermission("admin.SearchLedger")]
    public async Task<IActionResult> SearchLedger([FromServices] ILedgerQueryService featureService, [FromQuery] string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequest("userId is required.");
        }

        var systemId = _systemProvider.SystemId;
        var ledgerEntries = await featureService.SearchLedgerAsync(userId, systemId);
        return Ok(ledgerEntries);
    }

    [HttpGet("ledger/search-paged")]
    [RequirePermission("admin.SearchLedgerPaged")]
    public async Task<IActionResult> SearchLedgerPaged([FromServices] ILedgerQueryService featureService, [FromQuery] LedgerSearchFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(filter.UserId))
        {
            return BadRequest("userId is required.");
        }

        filter.SystemId ??= _systemProvider.SystemId;
        var result = await featureService.SearchLedgerPagedAsync(filter);
        return Ok(result);
    }
}
