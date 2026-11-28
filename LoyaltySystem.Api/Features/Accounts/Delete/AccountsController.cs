using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountsController
{
    [HttpDelete("{id}")]
    [RequirePermission("accounts.DeleteAccount")]
    public async Task<IActionResult> DeleteAccount(Guid id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");

        var success = await _accountService.DeleteAccountAsync(id, systemId);
        if (!success) return NotFound();

        return NoContent();
    }
}
