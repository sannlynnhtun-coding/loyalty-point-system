using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Accounts;

[ApiController]
[Route("api/v1/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;

    public AccountsController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet("{systemId}/{userId}")]
    public async Task<IActionResult> GetAccount(string systemId, string userId)
    {
        var account = await _accountService.GetAccountAsync(systemId, userId);
        if (account == null) return NotFound();

        return Ok(account);
    }

    [HttpGet("{id}/history")]
    public async Task<IActionResult> GetAccountHistory(Guid id)
    {
        var history = await _accountService.GetAccountHistoryAsync(id);
        return Ok(history);
    }
}
