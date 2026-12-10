using System.Reflection;
using LoyaltySystem.Api;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

internal static class ServiceRegistrationChecks
{
    internal static void Run(IConfiguration configuration, IWebHostEnvironment environment, Action<bool, string> check)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddSingleton(environment);
        services.AddDbContext<AppDbContext>(options => options.UseMySql("Server=127.0.0.1;Database=never_opened;User ID=unused;Password=unused", new MySqlServerVersion(new Version(8, 0, 44))));
        services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
        services.AddFeatures();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();
        var featureInterfaces = typeof(AdminController).Assembly.GetTypes().Where(t => t.IsInterface && t.Name.EndsWith("Service") && t.Namespace?.StartsWith("LoyaltySystem.Api.Features") == true).ToArray();
        check(featureInterfaces.All(type => services.Last(descriptor => descriptor.ServiceType == type).Lifetime == (type == typeof(IAdminTokenService) ? ServiceLifetime.Singleton : ServiceLifetime.Scoped)), "Feature services remain scoped and token service remains singleton");
        foreach (var service in featureInterfaces)
        {
            var first = scope.ServiceProvider.GetRequiredService(service);
            var second = scope.ServiceProvider.GetRequiredService(service);
            check(ReferenceEquals(first, second), "Canonical service resolves with expected lifetime: " + service.Name);
        }
        var actionServices = typeof(AdminController).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods()).SelectMany(m => m.GetParameters())
            .Where(p => p.GetCustomAttribute<FromServicesAttribute>() is not null).Select(p => p.ParameterType).Distinct();
        check(actionServices.All(type => scope.ServiceProvider.GetService(type) is not null), "Every injected endpoint feature service resolves without database startup");
        using var otherScope = provider.CreateScope();
        check(!ReferenceEquals(scope.ServiceProvider.GetRequiredService<AppDbContext>(), otherScope.ServiceProvider.GetRequiredService<AppDbContext>()), "AppDbContext is shared within a scope and isolated across requests");
        check(typeof(AdminController).Assembly.GetType("LoyaltySystem.Api.Features.Admin.IAdminService") is null && typeof(LoyaltySystem.App.Components.Routes).Assembly.GetType("LoyaltySystem.App.Services.LoyaltyApiClient") is null, "Obsolete aggregate service and API client are removed");
    }
}
