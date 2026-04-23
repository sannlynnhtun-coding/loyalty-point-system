namespace LoyaltySystem.Configuration;

public sealed class StageSettingsModel
{
    public string? ApiBaseAddress { get; set; }
    public ConnectionStringsSettings ConnectionStrings { get; set; } = new();
}

public sealed class ConnectionStringsSettings
{
    public string? DefaultConnection { get; set; }
}
