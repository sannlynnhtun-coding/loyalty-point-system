using Microsoft.AspNetCore.Authorization;
namespace LoyaltySystem.App.Services;
public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;
public sealed class PermissionAuthorizationHandler(LoyaltyApiClient api) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;
        var session = await api.GetAdminMeAsync(context.User.FindFirst("admin_token")?.Value);
        if (session?.Permissions.Contains(requirement.Permission, StringComparer.Ordinal) == true) context.Succeed(requirement);
    }
}
