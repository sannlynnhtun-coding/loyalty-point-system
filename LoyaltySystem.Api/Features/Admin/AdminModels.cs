namespace LoyaltySystem.Api.Features.Admin;

public class DashboardStatsResponse
{
    public int SystemsCount { get; set; }
    public int UserCount { get; set; }
    public int RulesCount { get; set; }
    public int PendingRedemptions { get; set; }
}

public class DashboardInsightsResponse
{
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int NetPointsMovement { get; set; }
    public double AveragePendingAgeHours { get; set; }
    public double OldestPendingAgeHours { get; set; }
    public List<DashboardTopItemDto> TopEventKeys { get; set; } = new();
    public List<DashboardTopItemDto> TopRewards { get; set; } = new();
}

public class DashboardTopItemDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AdminRuleDto
{
    public int Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
}

public class UpdateRuleDto
{
    public string SystemId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
}

public class AdminRedemptionDto
{
    public Guid Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public DateTime? RedeemedAt { get; set; }
}

public class AdminLedgerEntryDto
{
    public long Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public int PointDelta { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
}

public class UpdateRedemptionStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public class ReconciliationReportDto
{
    public string SystemName { get; set; } = string.Empty;
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public int StoredBalance { get; set; }
    public int LedgerBalance { get; set; }
    public int Difference { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class RedemptionSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? SearchTerm { get; set; }
    public string? Status { get; set; }
}

public class PendingRedemptionSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
}

public class LedgerSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string UserId { get; set; } = string.Empty;
}

public class RuleSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? EventKey { get; set; }
}
