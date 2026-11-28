using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountsController
{
    [HttpPost]
    [RequirePermission("accounts.CreateAccount")]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        if (string.IsNullOrWhiteSpace(dto.ExternalUserId))
            return BadRequest("Invalid account data.");

        var account = await _accountService.CreateAccountAsync(systemId, dto);
        return CreatedAtAction(nameof(GetAccountById), new { id = account.Id }, account);
    }
}
