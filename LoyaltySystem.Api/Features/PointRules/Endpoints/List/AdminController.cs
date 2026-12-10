using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("rules")]
    [RequirePermission("admin.GetRules")]
    public async Task<IActionResult> GetRules([FromServices] IPointRuleService featureService)
    {
        var systemId = _systemProvider.SystemId;
        var rules = await featureService.GetRulesAsync(systemId);
        return Ok(rules);
    }

    [HttpGet("rules/paged")]
    [RequirePermission("admin.GetRulesPaged")]
    public async Task<IActionResult> GetRulesPaged([FromServices] IPointRuleService featureService, [FromQuery] RuleSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await featureService.GetRulesPagedAsync(filter);
        return Ok(result);
    }
}
