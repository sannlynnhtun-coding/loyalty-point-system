namespace LoyaltySystem.Api.Features.Systems;

public class UpdateSystemRequest
{
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
}
