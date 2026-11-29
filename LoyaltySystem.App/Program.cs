using LoyaltySystem.Api;
using LoyaltySystem.App.Components;
using LoyaltySystem.Configuration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
builder.AddStageConfig(args);

#region Host the API in the same process for the local demo

ApiDatabaseSettings? demoDatabase = null;
Uri? demoApiAddress = null;

if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Demo:Enabled"))
{
    var demoUrl = builder.Configuration["urls"] ?? "http://localhost:11300";
    if (!Uri.TryCreate(demoUrl, UriKind.Absolute, out demoApiAddress)
        || demoApiAddress.Scheme != Uri.UriSchemeHttp
        || !demoApiAddress.IsLoopback
        || demoUrl.Contains(';'))
    {
        throw new InvalidOperationException("The demo requires one loopback HTTP address.");
    }

    if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("DefaultConnection"))
        || !string.IsNullOrWhiteSpace(builder.Configuration["Database:Provider"]))
    {
        throw new InvalidOperationException("Use the external API launch profile when a database is configured.");
    }

    builder.WebHost.UseUrls(demoUrl);
    demoDatabase = builder.AddLoyaltyApi();
}

#endregion

// Add services to the container.

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
var dataProtectionKeyPath = builder.Configuration["DataProtection:KeyRingPath"] ?? "data-protection-keys";
if (!Path.IsPathRooted(dataProtectionKeyPath))
{
    dataProtectionKeyPath = Path.Combine(builder.Environment.ContentRootPath, dataProtectionKeyPath);
}

Directory.CreateDirectory(dataProtectionKeyPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyPath));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Events.OnValidatePrincipal = async context =>
        {
            var api = context.HttpContext.RequestServices.GetRequiredService<LoyaltySystem.App.Services.LoyaltyApiClient>();
            var token = context.Principal?.FindFirst("admin_token")?.Value;
            var session = await api.GetAdminMeAsync(token);

            if (session == null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }
            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            foreach (var claim in identity.FindAll(ClaimTypes.Role).Concat(identity.FindAll("permission")).ToList()) identity.RemoveClaim(claim);
            identity.AddClaim(new Claim(ClaimTypes.Role, session.Role));
            identity.AddClaims(session.Permissions.Select(p => new Claim("permission", p)));

            if (token is not null)
                context.HttpContext.Features.Set(new LoyaltySystem.App.Services.RequestAdminSession(token, session));
        };
        options.Cookie.Name = "LoyaltyAdmin.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.SlidingExpiration = false;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, LoyaltySystem.App.Services.PermissionAuthorizationHandler>();
builder.Services.AddAuthorization(options => {
    options.AddPolicy("accounts.CreateAccount", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("accounts.CreateAccount")));
    options.AddPolicy("accounts.DeleteAccount", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("accounts.DeleteAccount")));
    options.AddPolicy("accounts.GetAccountById", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("accounts.GetAccountById")));
    options.AddPolicy("accounts.GetAccountHistory", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("accounts.GetAccountHistory")));
    options.AddPolicy("accounts.GetAccounts", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("accounts.GetAccounts")));
    options.AddPolicy("accounts.UpdateAccount", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("accounts.UpdateAccount")));
    options.AddPolicy("admin.AdjustPoints", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.AdjustPoints")));
    options.AddPolicy("admin.AdjustRewardStock", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.AdjustRewardStock")));
    options.AddPolicy("admin.CheckBalances", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.CheckBalances")));
    options.AddPolicy("admin.CreateRule", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.CreateRule")));
    options.AddPolicy("admin.DeleteRule", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.DeleteRule")));
    options.AddPolicy("admin.GetDailyReport", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetDailyReport")));
    options.AddPolicy("admin.GetDashboardInsights", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetDashboardInsights")));
    options.AddPolicy("admin.GetDashboardStats", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetDashboardStats")));
    options.AddPolicy("admin.GetPendingRedemptions", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetPendingRedemptions")));
    options.AddPolicy("admin.GetRedemptionHistory", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetRedemptionHistory")));
    options.AddPolicy("admin.GetRules", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetRules")));
    options.AddPolicy("admin.GetRulesPaged", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.GetRulesPaged")));
    options.AddPolicy("admin.Logout", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.Logout")));
    options.AddPolicy("admin.Me", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.Me")));
    options.AddPolicy("admin.PublishRule", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.PublishRule")));
    options.AddPolicy("admin.QuickLookup", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.QuickLookup")));
    options.AddPolicy("admin.RepairBalances", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.RepairBalances")));
    options.AddPolicy("admin.RotateApiKey", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.RotateApiKey")));
    options.AddPolicy("admin.RunReconciliation", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.RunReconciliation")));
    options.AddPolicy("admin.SearchLedger", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.SearchLedger")));
    options.AddPolicy("admin.SearchLedgerPaged", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.SearchLedgerPaged")));
    options.AddPolicy("admin.UpdateRedemptionStatus", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.UpdateRedemptionStatus")));
    options.AddPolicy("admin.UpdateRule", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("admin.UpdateRule")));
    options.AddPolicy("rewards.CreateReward", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("rewards.CreateReward")));
    options.AddPolicy("rewards.DeleteReward", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("rewards.DeleteReward")));
    options.AddPolicy("rewards.GetRewardById", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("rewards.GetRewardById")));
    options.AddPolicy("rewards.GetRewards", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("rewards.GetRewards")));
    options.AddPolicy("rewards.UpdateReward", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("rewards.UpdateReward")));
    options.AddPolicy("sandbox.Use", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("sandbox.Use")));
    options.AddPolicy("systems.CreateSystem", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("systems.CreateSystem")));
    options.AddPolicy("systems.DeleteSystem", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("systems.DeleteSystem")));
    options.AddPolicy("systems.GetSystems", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("systems.GetSystems")));
    options.AddPolicy("systems.GetSystemsPaged", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("systems.GetSystemsPaged")));
    options.AddPolicy("systems.UpdateSystem", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("systems.UpdateSystem")));
    options.AddPolicy("systems.ViewCredentials", policy => policy.RequireAuthenticatedUser().AddRequirements(new LoyaltySystem.App.Services.PermissionRequirement("systems.ViewCredentials")));
});

// Register the typed API Client
builder.Services.AddHttpClient<LoyaltySystem.App.Services.LoyaltyApiClient>(client => 
{
    var apiBaseAddress = builder.Configuration["ApiBaseAddress"] ?? "https://localhost:7176/";
    client.BaseAddress = demoApiAddress ?? new Uri(apiBaseAddress);
});

builder.Services.AddScoped<LoyaltySystem.App.Services.SystemStateService>();

var app = builder.Build();

if (demoDatabase is not null)
    await app.InitializeLoyaltyApi(demoDatabase);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

if (demoDatabase is not null)
    app.MapLoyaltyApi();

app.MapPost("/auth/login", async (HttpContext httpContext, LoyaltySystem.App.Services.LoyaltyApiClient apiClient) =>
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

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
