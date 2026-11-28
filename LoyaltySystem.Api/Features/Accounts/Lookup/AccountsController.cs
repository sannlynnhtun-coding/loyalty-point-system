using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountsController
{
    [HttpGet("lookup/{userId}")]
    public async Task<IActionResult> GetAccount(string userId)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var account = await _accountService.GetAccountAsync(systemId, userId);
        if (account == null) return NotFound();

        return Ok(account);
    }
}
