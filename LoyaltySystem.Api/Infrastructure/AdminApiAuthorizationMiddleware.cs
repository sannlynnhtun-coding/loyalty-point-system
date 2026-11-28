using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Infrastructure;

public class AdminApiAuthorizationMiddleware
{
    private readonly RequestDelegate _next;

    public AdminApiAuthorizationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAdminPrincipalAccessor principalAccessor, IAdminTokenService tokenService, AppDbContext dbContext)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        var isAdminRoute = path.StartsWith("/api/v1/admin", StringComparison.OrdinalIgnoreCase);
        if (path.Equals("/api/v1/admin/auth/login", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var bearer = context.Request.Headers.Authorization.ToString();
        var tokenValues = context.Request.Headers["x-admin-token"];
        if (bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) tokenValues = bearer[7..].Trim();
        if (tokenValues.Count == 0)
        {
            if (!isAdminRoute)
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Admin authentication is required.");
            return;
        }

        var token = tokenValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(token) || !tokenService.TryValidateToken(token, out var payload) || payload == null)
        {
            if (!isAdminRoute)
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid or expired admin session.");
            return;
        }

        var user = await dbContext.AdminUsers
            .Where(x => x.Id == payload.UserId && x.IsActive)
            .Select(x => new { x.Id, x.Username, x.Role })
            .FirstOrDefaultAsync();

        if (user == null || !await dbContext.AdminRoles.AnyAsync(r => r.Name == user.Role))
        {
            if (!isAdminRoute)
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Admin account was not found or is inactive.");
            return;
        }

        principalAccessor.SetCurrent(new AdminPrincipalContext
        {
            UserId = user.Id,
            Username = user.Username,
            Role = user.Role,
            Permissions = await dbContext.AdminRolePermissions.Where(p => p.RoleName == user.Role).Select(p => p.PermissionName).ToListAsync()
        });

        var actor = principalAccessor.Current!;
        context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
            new[] {
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, actor.UserId.ToString()),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, actor.Username),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, actor.Role)
            }.Concat(actor.Permissions.Select(p => new System.Security.Claims.Claim("permission", p))), "Bearer"));
        await _next(context);
    }
}
