using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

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
