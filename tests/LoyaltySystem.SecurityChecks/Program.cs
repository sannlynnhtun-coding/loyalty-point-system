using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using System.Reflection;

var checks = 0;
void Check(bool passed, string name) { if (!passed) throw new Exception(name); checks++; Console.WriteLine($"PASS {name}"); }
IConfiguration Config(string issuer = "test") => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
    ["Jwt:Key"] = "test-only-signing-key-with-at-least-32-bytes", ["Jwt:Issuer"] = issuer, ["Jwt:Audience"] = "test-admin"
}).Build();
var service = new AdminTokenService(Config(), new TestEnvironment());
var id = Guid.NewGuid();
var token = service.CreateToken(id, "auditor", "CustomRole", TimeSpan.FromMinutes(5));
Check(token.Split('.').Length == 3, "JWT format");
Check(service.TryValidateToken(token, out var actor) && actor!.UserId == id && actor.Role == "CustomRole", "JWT validates custom role and identity");
Check(!service.TryValidateToken(token[..^8] + "AAAAAAAA", out _), "Tampered signature rejected");
Check(!new AdminTokenService(Config("other-issuer"), new TestEnvironment()).TryValidateToken(token, out _), "Wrong issuer rejected");
var expired = service.CreateToken(id, "user", "Staff", TimeSpan.FromMilliseconds(150));
await Task.Delay(1100);
Check(!service.TryValidateToken(expired, out _), "Expired JWT rejected");
Check(!service.TryValidateToken("invalid", out _), "Malformed token rejected");
var accessor = new AdminPrincipalAccessor();
var services = new ServiceCollection().AddSingleton<IAdminPrincipalAccessor>(accessor).BuildServiceProvider();
AuthorizationFilterContext Context() => new(new ActionContext(new DefaultHttpContext { RequestServices = services }, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
var filter = new RequirePermissionAttribute("admin.AdjustPoints");
var context = Context(); filter.OnAuthorization(context);
Check(context.Result is UnauthorizedResult, "Anonymous action returns 401");
accessor.SetCurrent(new AdminPrincipalContext { UserId = id, Role = "Admin" });
context = Context(); filter.OnAuthorization(context);
Check(context.Result is StatusCodeResult { StatusCode: 403 }, "Admin without grant returns 403");
accessor.SetCurrent(new AdminPrincipalContext { UserId = id, Role = "CustomRole", Permissions = ["admin.AdjustPoints"] });
context = Context(); filter.OnAuthorization(context);
Check(context.Result == null, "Custom role with grant allowed");
accessor.Current!.Permissions.Clear();
context = Context(); filter.OnAuthorization(context);
Check(context.Result is StatusCodeResult { StatusCode: 403 }, "Grant revocation denied for existing principal");
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var migration = File.ReadAllText(Path.Combine(root, "LoyaltySystem.Database/Sql/20261004_dynamic_rbac.sql"));
foreach (var type in typeof(AdminController).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t)))
foreach (var permission in type.GetCustomAttributes<RequirePermissionAttribute>().Concat(type.GetMethods().SelectMany(m => m.GetCustomAttributes<RequirePermissionAttribute>())))
{
    // Verify all protected endpoint permission values have seeded catalog entries.
    var name = permission.Permission;
    Check(migration.Contains($"'{name}'"), $"Catalog includes {name}");
}
await BlazorSessionChecks.Run(Check);
await FeatureClientChecks.Run(Check);
ServiceRegistrationChecks.Run(Config(), new TestEnvironment(), Check);
WorkflowCompatibilityChecks.Run(root, args.Contains("--capture-contracts"), Check);
Console.WriteLine($"{checks} security checks passed.");

sealed class TestEnvironment : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "SecurityChecks";
    public string EnvironmentName { get; set; } = "Development";
    public string ContentRootPath { get; set; } = Path.GetTempPath();
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string WebRootPath { get; set; } = Path.GetTempPath();
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
