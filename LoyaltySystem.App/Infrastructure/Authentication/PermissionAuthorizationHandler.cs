using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed record RequestAdminSession(string Token, AdminMeResponse Session);

public sealed class PermissionAuthorizationHandler(AuthenticationApiClient api) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        #region Resolve the session for the current authorization check

        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var token = context.User.FindFirst("admin_token")?.Value;

        if (string.IsNullOrWhiteSpace(token))
            return;

        var requestSession = (context.Resource as HttpContext)?.Features.Get<RequestAdminSession>();
        var session = requestSession?.Token == token
            ? requestSession.Session
            : await api.GetAdminMeAsync(token);

        #endregion

        #region Apply the required permission

        if (session?.Permissions.Contains(requirement.Permission, StringComparer.Ordinal) == true)
            context.Succeed(requirement);

        #endregion
    }
}
