using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

[ApiController]
[Route("api/v1/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public AccountsController(IAccountService accountService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _accountService = accountService;
        _systemProvider = systemProvider;
    }

    [HttpGet("lookup/{userId}")]
    public async Task<IActionResult> GetAccount(string userId)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var account = await _accountService.GetAccountAsync(systemId, userId);
        if (account == null) return NotFound();

        return Ok(account);
    }

    [HttpGet("{id}/history")]
    [RequireAdminRole(AdminRoles.Staff)]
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
    
    // CRUD + Pagination
    [HttpGet]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetAccounts([FromQuery] AccountSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _accountService.GetAccountsAsync(filter);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetAccountById(Guid id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var account = await _accountService.GetAccountByIdAsync(id, systemId);
        if (account == null) return NotFound();
        return Ok(account);
    }

    [HttpPost]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        if (string.IsNullOrWhiteSpace(dto.ExternalUserId))
            return BadRequest("Invalid account data.");

        var account = await _accountService.CreateAccountAsync(systemId, dto);
        return CreatedAtAction(nameof(GetAccountById), new { id = account.Id }, account);
    }

    [HttpPut("{id}")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> UpdateAccount(Guid id, [FromBody] UpdateAccountDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var success = await _accountService.UpdateAccountAsync(id, systemId, dto);
        if (!success) return NotFound();

        return NoContent();
    }

    [HttpDelete("{id}")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> DeleteAccount(Guid id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var success = await _accountService.DeleteAccountAsync(id, systemId);
        if (!success) return NotFound();

        return NoContent();
    }
}
