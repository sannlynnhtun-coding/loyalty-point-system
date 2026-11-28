using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("redemptions/pending")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetPendingRedemptions([FromQuery] PendingRedemptionSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;

        var result = await _adminService.GetPendingRedemptionsPagedAsync(filter);
        return Ok(result);
    }
}
