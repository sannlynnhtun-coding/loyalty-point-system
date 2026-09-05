namespace LoyaltySystem.Api.Features.Accounts;

public class LoyaltyAccountResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string Tier { get; set; } = string.Empty;
}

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

public class AccountDto
{
    public Guid Id { get; set; }
    public string? SystemId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateAccountDto
{
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class UpdateAccountDto
{
    public string? FullName { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class AccountSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? Tier { get; set; }
    public string? SearchTerm { get; set; }
}
