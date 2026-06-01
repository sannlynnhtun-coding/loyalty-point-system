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

public class CreateSystemRequest
{
    public string SystemId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class UpdateSystemRequest
{
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class SystemSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public string? SearchTerm { get; set; }
}
