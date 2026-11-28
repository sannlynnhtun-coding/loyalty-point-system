using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountsController
{
    [HttpGet("{id}")]
    [RequirePermission("accounts.GetAccountById")]
    public async Task<IActionResult> GetAccountById(Guid id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var account = await _accountService.GetAccountByIdAsync(id, systemId);
        if (account == null) return NotFound();
        return Ok(account);
    }
}
