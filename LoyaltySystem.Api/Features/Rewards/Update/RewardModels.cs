namespace LoyaltySystem.Api.Features.Rewards;

public class UpdateRewardDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PointCost { get; set; }
    public int? StockQuantity { get; set; }
    public bool IsActive { get; set; }
}
