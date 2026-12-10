namespace LoyaltySystem.Api.Features.Rewards;

public class RewardSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? SearchTerm { get; set; }
    public bool? IsActive { get; set; }
    public string? StockFilter { get; set; } // LowStock, OutOfStock
}
