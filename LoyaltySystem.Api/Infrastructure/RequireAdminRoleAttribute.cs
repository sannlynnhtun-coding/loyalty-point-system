using LoyaltySystem.Api.Features.Admin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LoyaltySystem.Api.Infrastructure;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class RequireAdminRoleAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string _requiredRole;

    public RequireAdminRoleAttribute(string requiredRole)
    {
        _requiredRole = requiredRole;
    }

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var accessor = context.HttpContext.RequestServices.GetRequiredService<IAdminPrincipalAccessor>();
        var principal = accessor.Current;

        if (principal == null)
        {
            context.Result = new UnauthorizedObjectResult("Admin authentication is required.");
            return Task.CompletedTask;
        }

        if (!AdminRoles.HasRequiredRole(principal.Role, _requiredRole))
        {
            context.Result = new ObjectResult("You do not have permission for this action.")
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }
}
