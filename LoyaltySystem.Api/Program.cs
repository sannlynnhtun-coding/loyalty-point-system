using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Api.Features.EventProcessing;
using LoyaltySystem.Configuration;
using Microsoft.AspNetCore.DataProtection;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddStageConfig(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider, LoyaltySystem.Api.Infrastructure.CurrentSystemProvider>();
builder.Services.AddScoped<LoyaltySystem.Api.Infrastructure.IAdminPrincipalAccessor, LoyaltySystem.Api.Infrastructure.AdminPrincipalAccessor>();
var dataProtectionKeyPath = builder.Configuration["DataProtection:KeyRingPath"] ?? "data-protection-keys";
if (!Path.IsPathRooted(dataProtectionKeyPath))
{
    dataProtectionKeyPath = Path.Combine(builder.Environment.ContentRootPath, dataProtectionKeyPath);
}

Directory.CreateDirectory(dataProtectionKeyPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyPath));
builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();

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

// Add Application Services
builder.Services.AddScoped<ILoyaltyEventService, LoyaltyEventService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Accounts.IAccountService, LoyaltySystem.Api.Features.Accounts.AccountService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Rewards.IRewardService, LoyaltySystem.Api.Features.Rewards.RewardService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Redemptions.IRedemptionService, LoyaltySystem.Api.Features.Redemptions.RedemptionService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Systems.ISystemService, LoyaltySystem.Api.Features.Systems.SystemService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminService, LoyaltySystem.Api.Features.Admin.AdminService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminAuthService, LoyaltySystem.Api.Features.Admin.AdminAuthService>();
builder.Services.AddSingleton<LoyaltySystem.Api.Features.Admin.IAdminTokenService, LoyaltySystem.Api.Features.Admin.AdminTokenService>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Admin JWT returned by /api/v1/admin/auth/login."
    });
    c.OperationFilter<LoyaltySystem.Api.Infrastructure.SystemIdHeaderFilter>();
});

var app = builder.Build();

if (!mysql)
{
    #region Initialize the Turso schema and demo data

    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (localDemo)
            await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminUser>>());
    }
    catch (Exception error) when (error is not OperationCanceledException)
    {
        app.Logger.LogError(error, "Turso database initialization failed.");
        throw;
    }

    #endregion
}

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//    app.MapScalarApiReference(options =>
//    {
//        options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
//    });
//}

app.UseSwagger();
app.UseSwaggerUI();
app.MapScalarApiReference(options =>
{
    options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
});

app.UseHttpsRedirection();

app.UseAuthorization();
app.UseMiddleware<LoyaltySystem.Api.Infrastructure.AdminApiAuthorizationMiddleware>();
app.UseMiddleware<LoyaltySystem.Api.Infrastructure.PublicIntegrationAuthorizationMiddleware>();

app.MapControllers();

app.Run();
