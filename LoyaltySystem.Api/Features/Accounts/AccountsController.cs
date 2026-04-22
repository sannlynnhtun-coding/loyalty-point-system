using LoyaltySystem.Api.Features.Shared;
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

    [HttpGet("lookup/{systemId}/{userId}")]
    public async Task<IActionResult> GetAccount(string systemId, string userId)
    {
        var account = await _accountService.GetAccountAsync(systemId, userId);
        if (account == null) return NotFound();

        return Ok(account);
    }

    [HttpGet("{id}/history")]
    public async Task<IActionResult> GetAccountHistory(string id, [FromHeader(Name = "x-system-id")] string? systemId)
    {
        if (!Guid.TryParse(id, out _) && string.IsNullOrWhiteSpace(systemId))
        {
            return BadRequest("x-system-id header is required when searching by ExternalUserId.");
        }

        var history = await _accountService.GetAccountHistoryAsync(id, systemId);
        return Ok(history);
    }
    
    // CRUD + Pagination
    [HttpGet]
    public async Task<IActionResult> GetAccounts([FromQuery] AccountSearchFilterDto filter)
    {
        var result = await _accountService.GetAccountsAsync(filter);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetAccountById(Guid id)
    {
        var account = await _accountService.GetAccountByIdAsync(id);
        if (account == null) return NotFound();
        return Ok(account);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.SystemId) || string.IsNullOrWhiteSpace(dto.ExternalUserId))
            return BadRequest("Invalid account data.");

        var account = await _accountService.CreateAccountAsync(dto);
        return CreatedAtAction(nameof(GetAccountById), new { id = account.Id }, account);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAccount(Guid id, [FromBody] UpdateAccountDto dto)
    {
        var success = await _accountService.UpdateAccountAsync(id, dto);
        if (!success) return NotFound();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAccount(Guid id)
    {
        var success = await _accountService.DeleteAccountAsync(id);
        if (!success) return NotFound();

        return NoContent();
    }
}
