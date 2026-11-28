namespace LoyaltySystem.Api.Features.Accounts;

public class AccountHistoryDto
{
    public long Id { get; set; }
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int PointDelta { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public Guid? RewardId { get; set; }
    public string? RewardName { get; set; }
    public string? RedemptionStatus { get; set; }
    public DateTime? RedeemedAt { get; set; }
}
