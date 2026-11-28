namespace LoyaltySystem.Api.Features.Systems;

public class SystemDto
{
    public string SystemId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Guid? ApiKey { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastApiKeyRotatedAt { get; set; }
    public string? Password { get; set; }
}
