using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountsController
{
    [HttpGet("{id}/history")]
    [RequirePermission("accounts.GetAccountHistory")]
    public async Task<IActionResult> GetAccountHistory(string id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId))
        {
            return BadRequest("x-system-id header is required.");
        }

        var history = await _accountService.GetAccountHistoryAsync(id, systemId);
        return Ok(history);
    }
}
