using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public static class AdminRoles
{
    public const string Staff = "Staff";
    public const string Manager = "Manager";
    public const string Admin = "Admin";

    public static readonly string[] All = [Staff, Manager, Admin];

    public static bool IsValid(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return false;
        }

        return All.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    public static bool HasRequiredRole(string userRole, string requiredRole)
    {
        var userRank = RoleRank(userRole);
        var requiredRank = RoleRank(requiredRole);
        return userRank >= requiredRank;
    }

    private static int RoleRank(string role)
    {
        if (role.Equals(Admin, StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }

        if (role.Equals(Manager, StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        if (role.Equals(Staff, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return 0;
    }
}

public class AdminLoginRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AdminSessionDto
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
}

public class AdminMeResponse
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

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
    public List<DashboardTrendPointDto> DailyPointMovement { get; set; } = new();
    public List<DashboardTopItemDto> TopEventKeys { get; set; } = new();
    public List<DashboardTopItemDto> TopRewards { get; set; } = new();
}

public class DashboardTrendPointDto
{
    public DateTime Date { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
}

public class DashboardTopItemDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AdminRuleDto
{
    public int Id { get; set; }
    public string? SystemId { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime? PublishedAt { get; set; }
}

public class UpdateRuleDto
{
    public string? SystemId { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
    public string? Status { get; set; }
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
    public string? HandledBy { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? CancelReason { get; set; }
    public string? StaffNote { get; set; }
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
    [Required]
    public string Status { get; set; } = string.Empty;

    public string? StaffNote { get; set; }

    public string? Reason { get; set; }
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
    public string? Status { get; set; }
}

public class QuickLookupQuery
{
    public string? ExternalUserId { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class QuickLookupResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? SystemId { get; set; }
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string? Tier { get; set; }
    public List<AdminLedgerEntryDto> RecentPointHistory { get; set; } = new();
    public List<QuickLookupRewardDto> AvailableRewards { get; set; } = new();
    public List<AdminRedemptionDto> RecentClaims { get; set; } = new();
}

public class QuickLookupRewardDto
{
    public Guid RewardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public int StockQuantity { get; set; }
}

public class PointAdjustmentRequest
{
    [Required]
    public string ExternalUserId { get; set; } = string.Empty;

    public string? SystemId { get; set; }

    [Required]
    public string AdjustmentType { get; set; } = string.Empty; // Add / Deduct

    [Range(1, int.MaxValue)]
    public int Points { get; set; }

    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class PointAdjustmentResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int PreviousBalance { get; set; }
    public int NewBalance { get; set; }
}

public class RewardStockAdjustmentRequest
{
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class RewardStockAdjustmentResponse
{
    public Guid RewardId { get; set; }
    public int PreviousStock { get; set; }
    public int NewStock { get; set; }
}

public class RotateApiKeyResponse
{
    public string SystemId { get; set; } = string.Empty;
    public Guid? ApiKey { get; set; }
    public DateTime? LastRotated { get; set; }
}

public class DailyReportResponse
{
    public DateTime Date { get; set; }
    public string? SystemId { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int PendingClaims { get; set; }
    public int LowStockRewards { get; set; }
}
