namespace LoyaltySystem.Api.Features.Accounts;

public class AccountSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? Tier { get; set; }
    public string? SearchTerm { get; set; }
}
