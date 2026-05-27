using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

[ApiController]
[Route("api/v1/admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public AdminController(IAdminService adminService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _adminService = adminService;
        _systemProvider = systemProvider;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetDashboardStats()
    {
        var systemId = _systemProvider.SystemId;
        var stats = await _adminService.GetDashboardStatsAsync(systemId);
        return Ok(stats);
    }

    [HttpGet("dashboard/insights")]
    public async Task<IActionResult> GetDashboardInsights([FromQuery] int days = 7)
    {
        var systemId = _systemProvider.SystemId;
        var insights = await _adminService.GetDashboardInsightsAsync(systemId, days);
        return Ok(insights);
    }

    [HttpGet("rules")]
    public async Task<IActionResult> GetRules()
    {
        var systemId = _systemProvider.SystemId;
        var rules = await _adminService.GetRulesAsync(systemId);
        return Ok(rules);
    }

    [HttpGet("rules/paged")]
    public async Task<IActionResult> GetRulesPaged([FromQuery] RuleSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.GetRulesPagedAsync(filter);
        return Ok(result);
    }

    [HttpPost("rules")]
    public async Task<IActionResult> CreateRule([FromBody] AdminRuleDto dto)
    {
        dto.SystemId ??= _systemProvider.SystemId;
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
            return BadRequest("Invalid rule data.");

        var newRule = await _adminService.CreateRuleAsync(dto);
        return Created("", newRule);
    }

    [HttpPut("rules/{id}")]
    public async Task<IActionResult> UpdateRule(int id, [FromBody] UpdateRuleDto dto)
    {
        dto.SystemId ??= _systemProvider.SystemId;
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
    public async Task<IActionResult> GetPendingRedemptions([FromQuery] PendingRedemptionSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;

        var result = await _adminService.GetPendingRedemptionsPagedAsync(filter);
        return Ok(result);
    }

    [HttpPut("redemptions/{id}/status")]
    public async Task<IActionResult> UpdateRedemptionStatus(Guid id, [FromBody] UpdateRedemptionStatusRequest request)
    {
        try
        {
            var success = await _adminService.UpdateRedemptionStatusAsync(id, request.Status);
            if (!success) return NotFound("Reward claim not found.");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok();
    }

    [HttpGet("redemptions/history")]
    public async Task<IActionResult> GetRedemptionHistory([FromQuery] RedemptionSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.GetRedemptionHistoryAsync(filter);
        return Ok(result);
    }

    [HttpGet("ledger/search")]
    public async Task<IActionResult> SearchLedger([FromQuery] string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest("userId is required.");
        var systemId = _systemProvider.SystemId;

        var ledgerEntries = await _adminService.SearchLedgerAsync(userId, systemId);
        return Ok(ledgerEntries);
    }

    [HttpGet("ledger/search-paged")]
    public async Task<IActionResult> SearchLedgerPaged([FromQuery] LedgerSearchFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(filter.UserId)) return BadRequest("userId is required.");
        filter.SystemId ??= _systemProvider.SystemId;

        var result = await _adminService.SearchLedgerPagedAsync(filter);
        return Ok(result);
    }

    [HttpPost("reconcile")]
    public async Task<IActionResult> RunReconciliation([FromQuery] string? systemId, [FromQuery] bool autoRepair = false)
    {
        systemId ??= _systemProvider.SystemId;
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
