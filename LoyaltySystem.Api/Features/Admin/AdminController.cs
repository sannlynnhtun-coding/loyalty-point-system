using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

[ApiController]
[Route("api/v1/admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetDashboardStats([FromHeader(Name = "x-system-id")] string? systemId)
    {
        var stats = await _adminService.GetDashboardStatsAsync(systemId);
        return Ok(stats);
    }

    [HttpGet("dashboard/insights")]
    public async Task<IActionResult> GetDashboardInsights(
        [FromQuery] int days = 7,
        [FromHeader(Name = "x-system-id")] string? systemId = null)
    {
        var insights = await _adminService.GetDashboardInsightsAsync(systemId, days);
        return Ok(insights);
    }

    [HttpGet("rules")]
    public async Task<IActionResult> GetRules([FromHeader(Name = "x-system-id")] string? systemId)
    {
        var rules = await _adminService.GetRulesAsync(systemId);
        return Ok(rules);
    }

    [HttpGet("rules/paged")]
    public async Task<IActionResult> GetRulesPaged([FromQuery] RuleSearchFilterDto filter)
    {
        var result = await _adminService.GetRulesPagedAsync(filter);
        return Ok(result);
    }

    [HttpPost("rules")]
    public async Task<IActionResult> CreateRule([FromBody] AdminRuleDto dto)
    {
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
            return BadRequest("Invalid rule data.");

        var newRule = await _adminService.CreateRuleAsync(dto);
        return Created("", newRule);
    }

    [HttpPut("rules/{id}")]
    public async Task<IActionResult> UpdateRule(int id, [FromBody] UpdateRuleDto dto)
    {
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
            return BadRequest("Invalid rule data.");

        var success = await _adminService.UpdateRuleAsync(id, dto);
        if (!success) return NotFound("Rule not found.");

        return NoContent();
    }

    [HttpDelete("rules/{id}")]
    public async Task<IActionResult> DeleteRule(int id)
    {
        var success = await _adminService.DeleteRuleAsync(id);
        if (!success) return NotFound("Rule not found.");

        return Ok();
    }

    [HttpGet("redemptions/pending")]
    public async Task<IActionResult> GetPendingRedemptions(
        [FromQuery] PendingRedemptionSearchFilterDto filter,
        [FromHeader(Name = "x-system-id")] string? systemId)
    {
        if (string.IsNullOrWhiteSpace(filter.SystemId) && !string.IsNullOrWhiteSpace(systemId))
        {
            filter.SystemId = systemId;
        }

        var result = await _adminService.GetPendingRedemptionsPagedAsync(filter);
        return Ok(result);
    }

    [HttpPut("redemptions/{id}/status")]
    public async Task<IActionResult> UpdateRedemptionStatus(Guid id, [FromBody] UpdateRedemptionStatusRequest request)
    {
        var success = await _adminService.UpdateRedemptionStatusAsync(id, request.Status);
        if (!success) return NotFound("Redemption not found");

        return Ok();
    }

    [HttpGet("redemptions/history")]
    public async Task<IActionResult> GetRedemptionHistory([FromQuery] RedemptionSearchFilterDto filter)
    {
        var result = await _adminService.GetRedemptionHistoryAsync(filter);
        return Ok(result);
    }

    [HttpGet("ledger/search")]
    public async Task<IActionResult> SearchLedger([FromQuery] string userId, [FromQuery] string? systemId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest("userId is required.");

        var ledgerEntries = await _adminService.SearchLedgerAsync(userId, systemId);
        return Ok(ledgerEntries);
    }

    [HttpGet("ledger/search-paged")]
    public async Task<IActionResult> SearchLedgerPaged([FromQuery] LedgerSearchFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(filter.UserId)) return BadRequest("userId is required.");

        var result = await _adminService.SearchLedgerPagedAsync(filter);
        return Ok(result);
    }

    [HttpPost("reconcile")]
    public async Task<IActionResult> RunReconciliation([FromQuery] string? systemId, [FromQuery] bool autoRepair = false)
    {
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair);
        return Ok(result);
    }

    private static bool IsValidRule(string? systemId, string? eventKey, string? calculationType, decimal value)
    {
        if (string.IsNullOrWhiteSpace(systemId) || string.IsNullOrWhiteSpace(eventKey) || value <= 0)
        {
            return false;
        }

        return calculationType is "Ratio" or "Flat";
    }
}
