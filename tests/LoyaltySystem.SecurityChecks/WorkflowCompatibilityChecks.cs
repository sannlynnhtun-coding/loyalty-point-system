using System.Reflection;
using System.Text.Json;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

internal static class WorkflowCompatibilityChecks
{
    internal static void Run(string root, bool capture, Action<bool, string> check)
    {
        var api = typeof(AdminController).Assembly;
        var endpoints = api.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
                .Select(m => new
                {
                    Controller = t.FullName, Action = m.Name,
                    Prefix = t.GetCustomAttribute<RouteAttribute>()?.Template,
                    Routes = m.GetCustomAttributes<HttpMethodAttribute>().Select(a => string.Join(",", a.HttpMethods) + " " + a.Template).Order().ToArray(),
                    Permissions = t.GetCustomAttributes<RequirePermissionAttribute>().Concat(m.GetCustomAttributes<RequirePermissionAttribute>()).Select(a => a.Permission).Order().ToArray(),
                    Parameters = m.GetParameters().Where(p => p.GetCustomAttribute<FromServicesAttribute>() == null)
                        .Select(p => p.Name + ":" + p.ParameterType + ":" + string.Join(",", p.GetCustomAttributes().Where(a => a is FromBodyAttribute or FromQueryAttribute or FromRouteAttribute).Select(a => a.GetType().Name))).ToArray()
                })).OrderBy(e => e.Controller).ThenBy(e => e.Action).ToArray();
        var app = typeof(LoyaltySystem.App.Components.Routes).Assembly;
        var pages = app.GetTypes().SelectMany(t => t.GetCustomAttributes<Microsoft.AspNetCore.Components.RouteAttribute>()
            .Select(a => t.FullName + ":" + a.Template)).Order().ToArray();
        var contracts = api.GetTypes().Concat(app.GetTypes())
            .Where(t => t.IsPublic && t.IsClass && !t.ContainsGenericParameters && !typeof(ControllerBase).IsAssignableFrom(t)
                && !typeof(Microsoft.AspNetCore.Components.ComponentBase).IsAssignableFrom(t)
                && (t.Namespace?.StartsWith("LoyaltySystem.Api.Features") == true || t.Namespace == "LoyaltySystem.App.Services")
                && t.GetProperties().Length > 0)
            .Select(t => new { Type = t.FullName, Properties = t.GetProperties().Select(p => p.Name + ":" + p.PropertyType).Order().ToArray() })
            .OrderBy(t => t.Type).ToArray();
        var actual = JsonSerializer.Serialize(new { Endpoints = endpoints, Pages = pages, Contracts = contracts }, new JsonSerializerOptions { WriteIndented = true });
        var file = Path.Combine(root, "tests/LoyaltySystem.SecurityChecks/workflow-baseline.json");
        if (capture)
        {
            File.WriteAllText(file, actual + Environment.NewLine);
            Console.WriteLine("Captured workflow baseline without starting the application or database.");
        }
        else check(File.ReadAllText(file).Trim() == actual.Trim(), "Routes, action binding, permissions, Razor identities and DTO property contracts match baseline");
    }
}
