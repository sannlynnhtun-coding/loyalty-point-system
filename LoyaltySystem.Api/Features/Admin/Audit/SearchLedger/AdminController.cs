using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("ledger/search")]
    [RequirePermission("admin.SearchLedger")]
    public async Task<IActionResult> SearchLedger([FromQuery] string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequest("userId is required.");
        }

        var systemId = _systemProvider.SystemId;
        var ledgerEntries = await _adminService.SearchLedgerAsync(userId, systemId);
        return Ok(ledgerEntries);
    }

    [HttpGet("ledger/search-paged")]
    [RequirePermission("admin.SearchLedgerPaged")]
    public async Task<IActionResult> SearchLedgerPaged([FromQuery] LedgerSearchFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(filter.UserId))
        {
            return BadRequest("userId is required.");
        }

        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.SearchLedgerPagedAsync(filter);
        return Ok(result);
    }
}
