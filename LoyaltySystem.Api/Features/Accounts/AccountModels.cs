namespace LoyaltySystem.Api.Features.Accounts;

public class LoyaltyAccountResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string Tier { get; set; } = string.Empty;
}

public class AccountHistoryDto
{
    public long Id { get; set; }
    public int PointDelta { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
}
