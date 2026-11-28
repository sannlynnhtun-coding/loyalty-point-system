using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("customers/quick-lookup")]
    [RequirePermission("admin.QuickLookup")]
    public async Task<IActionResult> QuickLookup([FromQuery] QuickLookupQuery query)
    {
        var data = await _adminService.QuickLookupAsync(query, _systemProvider.SystemId);
        if (data == null)
        {
            return NotFound("Customer not found.");
        }

        return Ok(data);
    }
}
