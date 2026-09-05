using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

[ApiController]
[Route("api/v1/admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IAdminAuthService _adminAuthService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;
    private readonly IAdminPrincipalAccessor _principalAccessor;

    public AdminController(
        IAdminService adminService,
        IAdminAuthService adminAuthService,
        LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider,
        IAdminPrincipalAccessor principalAccessor)
    {
        _adminService = adminService;
        _adminAuthService = adminAuthService;
        _systemProvider = systemProvider;
        _principalAccessor = principalAccessor;
    }

    [HttpPost("auth/login")]
    public async Task<IActionResult> Login([FromBody] AdminLoginRequest request)
    {
        var session = await _adminAuthService.LoginAsync(request);
        if (session == null)
        {
            return Unauthorized("Invalid username or password.");
        }

        return Ok(session);
    }

    [HttpPost("auth/logout")]
    [RequireAdminRole(AdminRoles.Staff)]
    public IActionResult Logout()
    {
        return Ok(new { success = true });
    }

    [HttpGet("auth/me")]
    [RequireAdminRole(AdminRoles.Staff)]
    public IActionResult Me()
    {
        var actor = GetCurrentActor();
        return Ok(new AdminMeResponse
        {
            UserId = actor.UserId,
            Username = actor.Username,
            Role = actor.Role
        });
    }

    [HttpGet("stats")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetDashboardStats()
    {
        var systemId = _systemProvider.SystemId;
        var stats = await _adminService.GetDashboardStatsAsync(systemId);
        return Ok(stats);
    }

    [HttpGet("dashboard/insights")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetDashboardInsights([FromQuery] int days = 7)
    {
        var systemId = _systemProvider.SystemId;
        var insights = await _adminService.GetDashboardInsightsAsync(systemId, days);
        return Ok(insights);
    }

    [HttpGet("rules")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetRules()
    {
        var systemId = _systemProvider.SystemId;
        var rules = await _adminService.GetRulesAsync(systemId);
        return Ok(rules);
    }

    [HttpGet("rules/paged")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetRulesPaged([FromQuery] RuleSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.GetRulesPagedAsync(filter);
        return Ok(result);
    }

    [HttpPost("rules")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> CreateRule([FromBody] AdminRuleDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
        if (dto.SystemId != null && !string.Equals(dto.SystemId, systemId, StringComparison.Ordinal)) return BadRequest("Rule system must match x-system-id.");
        dto.SystemId = systemId;
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
        {
            return BadRequest("Invalid rule data.");
        }

        var newRule = await _adminService.CreateRuleAsync(dto);
        return Created("", newRule);
    }

    [HttpPut("rules/{id}")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> UpdateRule(int id, [FromBody] UpdateRuleDto dto)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
        if (dto.SystemId != null && !string.Equals(dto.SystemId, systemId, StringComparison.Ordinal)) return BadRequest("Rule system must match x-system-id.");
        dto.SystemId = systemId;
        if (!IsValidRule(dto.SystemId, dto.EventKey, dto.CalculationType, dto.Value))
        {
            return BadRequest("Invalid rule data.");
        }

        var success = await _adminService.UpdateRuleAsync(id, systemId, dto);
        if (!success)
        {
            return NotFound("Rule not found.");
        }

        return NoContent();
    }

    [HttpPost("rules/{id}/publish")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> PublishRule(int id)
    {
        try
        {
            var systemId = _systemProvider.SystemId;
            if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
            var result = await _adminService.PublishRuleAsync(id, systemId);
            if (result == null)
            {
                return NotFound("Rule not found.");
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("rules/{id}")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> DeleteRule(int id)
    {
        var systemId = _systemProvider.SystemId;
        if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
        var success = await _adminService.DeleteRuleAsync(id, systemId);
        if (!success)
        {
            return NotFound("Rule not found.");
        }

        return Ok();
    }

    [HttpGet("redemptions/pending")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetPendingRedemptions([FromQuery] PendingRedemptionSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;

        var result = await _adminService.GetPendingRedemptionsPagedAsync(filter);
        return Ok(result);
    }

    [HttpPut("redemptions/{id}/status")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> UpdateRedemptionStatus(Guid id, [FromBody] UpdateRedemptionStatusRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            var systemId = _systemProvider.SystemId;
            if (string.IsNullOrWhiteSpace(systemId)) return BadRequest("x-system-id header is required.");
            var success = await _adminService.UpdateRedemptionStatusAsync(
                id,
                systemId,
                request.Status,
                actor.Username,
                request.StaffNote,
                request.Reason);

            if (!success)
            {
                return NotFound("Reward claim not found.");
            }
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok();
    }

    [HttpGet("redemptions/history")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetRedemptionHistory([FromQuery] RedemptionSearchFilterDto filter)
    {
        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.GetRedemptionHistoryAsync(filter);
        return Ok(result);
    }

    [HttpGet("ledger/search")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> SearchLedger([FromQuery] string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequest("userId is required.");
        }

        var systemId = _systemProvider.SystemId;
        var ledgerEntries = await _adminService.SearchLedgerAsync(userId, systemId);
        return Ok(ledgerEntries);
    }

    [HttpGet("ledger/search-paged")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> SearchLedgerPaged([FromQuery] LedgerSearchFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(filter.UserId))
        {
            return BadRequest("userId is required.");
        }

        filter.SystemId ??= _systemProvider.SystemId;
        var result = await _adminService.SearchLedgerPagedAsync(filter);
        return Ok(result);
    }

    [HttpGet("customers/quick-lookup")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> QuickLookup([FromQuery] QuickLookupQuery query)
    {
        var data = await _adminService.QuickLookupAsync(query, _systemProvider.SystemId);
        if (data == null)
        {
            return NotFound("Customer not found.");
        }

        return Ok(data);
    }

    [HttpPost("points/adjust")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> AdjustPoints([FromBody] PointAdjustmentRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            request.SystemId ??= _systemProvider.SystemId;
            var result = await _adminService.AdjustPointsAsync(request, actor, _systemProvider.SystemId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("rewards/{id:guid}/stock-adjustments")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> AdjustRewardStock(Guid id, [FromBody] RewardStockAdjustmentRequest request)
    {
        try
        {
            var actor = GetCurrentActor();
            var result = await _adminService.AdjustRewardStockAsync(id, request, actor, _systemProvider.SystemId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("systems/{systemId}/rotate-api-key")]
    [RequireAdminRole(AdminRoles.Admin)]
    public async Task<IActionResult> RotateApiKey(string systemId)
    {
        var result = await _adminService.RotateApiKeyAsync(systemId);
        if (result == null)
        {
            return NotFound("System not found.");
        }

        return Ok(result);
    }

    [HttpGet("reports/daily")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> GetDailyReport([FromQuery] DateTime? date = null)
    {
        var report = await _adminService.GetDailyReportAsync(date, _systemProvider.SystemId, lowStockThreshold: 5);
        return Ok(report);
    }

    [HttpPost("reconcile")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> RunReconciliation([FromQuery] string? systemId, [FromQuery] bool autoRepair = false)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair);
        return Ok(result);
    }

    [HttpPost("reconcile/check")]
    [RequireAdminRole(AdminRoles.Staff)]
    public async Task<IActionResult> CheckBalances([FromQuery] string? systemId = null)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair: false);
        return Ok(result);
    }

    [HttpPost("reconcile/repair")]
    [RequireAdminRole(AdminRoles.Manager)]
    public async Task<IActionResult> RepairBalances([FromQuery] string? systemId = null)
    {
        systemId ??= _systemProvider.SystemId;
        var result = await _adminService.RunReconciliationAsync(systemId, autoRepair: true);
        return Ok(result);
    }

    private AdminPrincipalContext GetCurrentActor()
    {
        return _principalAccessor.Current ?? throw new InvalidOperationException("Admin identity is missing.");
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
