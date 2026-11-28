using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class AdminRuleDto
{
    public int Id { get; set; }
    public string? SystemId { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime? PublishedAt { get; set; }
}
