using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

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
