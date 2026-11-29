using LoyaltySystem.Api.Infrastructure;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using Scalar.AspNetCore;

namespace LoyaltySystem.Api;

public static class ApiHosting
{
    public static ApiDatabaseSettings AddLoyaltyApi(this WebApplicationBuilder builder)
    {
        #region Register the API and its documentation

        var services = builder.Services;
        services.AddControllers().AddApplicationPart(typeof(ApiHosting).Assembly);
        services.AddHttpContextAccessor();
        services.AddScoped<LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider, LoyaltySystem.Api.Infrastructure.CurrentSystemProvider>();
        services.AddScoped<LoyaltySystem.Api.Infrastructure.IAdminPrincipalAccessor, LoyaltySystem.Api.Infrastructure.AdminPrincipalAccessor>();
        services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
        services.AddFeatures();

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme {
                Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
                Description = "Admin JWT returned by /api/v1/admin/auth/login."
            });
            c.OperationFilter<LoyaltySystem.Api.Infrastructure.SystemIdHeaderFilter>();
        });

        #endregion

        #region Configure the database provider

        var mysql = string.Equals(builder.Configuration["Database:Provider"], "MySql", StringComparison.OrdinalIgnoreCase);
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        var localDemo = !mysql && builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(connectionString);

        if (localDemo)
        {
            var dataPath = Path.Combine(builder.Environment.ContentRootPath, "data");
            Directory.CreateDirectory(dataPath);
            connectionString = new DbConnectionStringBuilder
            {
                ["Data Source"] = Path.Combine(dataPath, "loyalty.db").Replace('\\', '/'),
                ["Foreign Keys"] = true
            }.ConnectionString;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection outside the local demo.");

        builder.Services.AddDbContext<AppDbContext>(options =>
        {
            if (mysql)
                options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 13)));
            else
                options.UseTurso(connectionString);
        });

        #endregion

        return new ApiDatabaseSettings(InitializeSchema: !mysql, SeedDemo: localDemo);
    }

    public static async Task InitializeLoyaltyApi(this WebApplication app, ApiDatabaseSettings settings)
    {
        if (settings.InitializeSchema)
        {
            #region Initialize the Turso schema and demo data

            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureCreatedAsync();

                if (settings.SeedDemo)
                    await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminUser>>());
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                app.Logger.LogError(error, "Turso database initialization failed.");
                throw;
            }

            #endregion
        }
    }

    public static void MapLoyaltyApi(this WebApplication app)
    {
        #region Apply API authentication only to API requests

        app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api =>
        {
            api.UseMiddleware<AdminApiAuthorizationMiddleware>();
            api.UseMiddleware<PublicIntegrationAuthorizationMiddleware>();
        });

        #endregion

        #region Expose controllers and API documentation

        app.UseSwagger();
        app.UseSwaggerUI();
        app.MapScalarApiReference(options =>
        {
            options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
        });
        app.MapControllers();

        #endregion
    }
}

public sealed record ApiDatabaseSettings(bool InitializeSchema, bool SeedDemo);
