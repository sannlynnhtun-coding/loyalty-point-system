using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class RotateApiKeyResponse
{
    public string SystemId { get; set; } = string.Empty;
    public Guid? ApiKey { get; set; }
    public DateTime? LastRotated { get; set; }
}
