namespace LoyaltySystem.Api.Features.Accounts;

public class UpdateAccountDto
{
    public string? FullName { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}
