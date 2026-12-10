using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("rules")]
    [RequirePermission("admin.CreateRule")]
    public async Task<IActionResult> CreateRule([FromServices] IPointRuleService featureService, [FromBody] AdminRuleDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
        if (dto.SystemId != null && !string.Equals(dto.SystemId, systemId, StringComparison.Ordinal)) return BadRequest("Rule system must match x-system-id.");
        dto.SystemId = systemId;
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
        {
            return BadRequest("Invalid rule data.");
        }

        var newRule = await featureService.CreateRuleAsync(dto);
        return Created("", newRule);
    }
}
