namespace LoyaltySystem.Api.Features.Shared.SystemScope;
internal static class SystemScope
{

    public static string ResolveSystemId(string? requestedSystemId, string? defaultSystemId)
    {
        if (!string.IsNullOrWhiteSpace(requestedSystemId))
        {
            return requestedSystemId.Trim();
        }

        return string.IsNullOrWhiteSpace(defaultSystemId) ? string.Empty : defaultSystemId.Trim();
    }

}
