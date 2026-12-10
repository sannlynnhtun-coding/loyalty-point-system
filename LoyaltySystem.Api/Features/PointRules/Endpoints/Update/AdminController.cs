using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPut("rules/{id}")]
    [RequirePermission("admin.UpdateRule")]
    public async Task<IActionResult> UpdateRule([FromServices] IPointRuleService featureService, int id, [FromBody] UpdateRuleDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
        if (dto.SystemId != null && !string.Equals(dto.SystemId, systemId, StringComparison.Ordinal)) return BadRequest("Rule system must match x-system-id.");
        dto.SystemId = systemId;
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
        {
            return BadRequest("Invalid rule data.");
        }

        var success = await featureService.UpdateRuleAsync(id, systemId, dto);
        if (!success)
        {
            return NotFound("Rule not found.");
        }

        return NoContent();
    }
}
