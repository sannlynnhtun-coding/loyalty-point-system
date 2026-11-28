using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountsController
{
    [HttpGet]
    [RequirePermission("accounts.GetAccounts")]
    public async Task<IActionResult> GetAccounts([FromQuery] AccountSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _accountService.GetAccountsAsync(filter);
        return Ok(result);
    }
}
