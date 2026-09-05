using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Infrastructure;

/// <summary>
/// Authenticates the externally callable integration endpoints.  A system id
/// alone is a routing value, not a credential.
/// </summary>
public sealed class PublicIntegrationAuthorizationMiddleware
{
    private readonly RequestDelegate _next;

    public PublicIntegrationAuthorizationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        if (!IsIntegrationPath(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var systemId = context.Request.Headers["x-system-id"].FirstOrDefault();
        var apiKeyValue = context.Request.Headers["x-api-key"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(systemId) || !Guid.TryParse(apiKeyValue, out var apiKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Valid x-system-id and x-api-key headers are required.");
            return;
        }

        var isValid = await dbContext.LoyaltySystems
            .AnyAsync(system => system.SystemId == systemId && system.ApiKey == apiKey);

        if (!isValid)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid integration credentials.");
            return;
        }

        await _next(context);
    }

    private static bool IsIntegrationPath(PathString path) =>
        path.StartsWithSegments("/api/v1/events") ||
        path.StartsWithSegments("/api/v1/redemption") ||
        path.StartsWithSegments("/api/v1/rewards/active") ||
        path.StartsWithSegments("/api/v1/accounts/lookup");
}
