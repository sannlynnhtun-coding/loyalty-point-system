using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class UpdateRedemptionStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;

    public string? StaffNote { get; set; }

    public string? Reason { get; set; }
}
