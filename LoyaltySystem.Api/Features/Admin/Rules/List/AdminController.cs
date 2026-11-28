using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("rules")]
    [RequirePermission("admin.GetRules")]
    public async Task<IActionResult> GetRules()
    {
        var systemId = _systemProvider.SystemId;
        var rules = await _adminService.GetRulesAsync(systemId);
        return Ok(rules);
    }

    [HttpGet("rules/paged")]
    [RequirePermission("admin.GetRulesPaged")]
    public async Task<IActionResult> GetRulesPaged([FromQuery] RuleSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.GetRulesPagedAsync(filter);
        return Ok(result);
    }
}
