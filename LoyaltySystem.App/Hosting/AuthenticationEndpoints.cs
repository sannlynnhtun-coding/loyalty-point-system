using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
namespace LoyaltySystem.App.Hosting;
public static class AuthenticationEndpoints
{
 public static void MapAccountEndpoints(this WebApplication app)
 {
app.MapPost("/auth/login", async (HttpContext httpContext, LoyaltySystem.App.Services.AuthenticationApiClient apiClient) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var username = form["username"].ToString();
    var password = form["password"].ToString();
    var returnUrl = form["returnUrl"].ToString();

    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
    {
        return Results.Redirect("/login?error=missing");
    }

    var session = await apiClient.LoginAdminAsync(new LoyaltySystem.App.Services.AdminLoginRequest
    {
        Username = username,
        Password = password
    });

    if (session == null)
    {
        return Results.Redirect("/login?error=invalid");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, session.UserId.ToString()),
        new(ClaimTypes.Name, session.Username),
        new(ClaimTypes.Role, session.Role),
        new("admin_token", session.Token),
        new("admin_token_exp", session.ExpiresAtUtc.ToString("O"))
    };

    claims.AddRange(session.Permissions.Select(p => new Claim("permission", p)));
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
    {
        IsPersistent = true,
        ExpiresUtc = session.ExpiresAtUtc
    });

    #region Redirect to a validated local path after sign-in

    var urlHelper = new UrlHelper(new ActionContext
    {
        HttpContext = httpContext,
        RouteData = httpContext.GetRouteData()
    });

    var destination = returnUrl.StartsWith('/') && urlHelper.IsLocalUrl(returnUrl)
        ? returnUrl
        : "/";

    return Results.LocalRedirect(destination);

    #endregion
}).DisableAntiforgery();

app.MapPost("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
}).DisableAntiforgery();

app.MapGet("/auth/me", (HttpContext httpContext) =>
{
    if (httpContext.User?.Identity?.IsAuthenticated != true)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new
    {
        Username = httpContext.User.Identity?.Name,
        Role = httpContext.User.FindFirst(ClaimTypes.Role)?.Value
    });
});


 }
}
