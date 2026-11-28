using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace LoyaltySystem.Api.Infrastructure;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(string permission) : Attribute, IAuthorizationFilter
{
    public string Permission { get; } = permission;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var actor = context.HttpContext.RequestServices.GetRequiredService<IAdminPrincipalAccessor>().Current;
        if (actor == null) context.Result = new UnauthorizedResult();
        else if (!actor.Permissions.Contains(Permission, StringComparer.Ordinal))
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }
}
