namespace LoyaltySystem.Api.Features.Redemptions;

public class RedemptionClaimRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public Guid RewardId { get; set; }
    public string? Notes { get; set; }
    public string? ReferenceId { get; set; }
}
