using LoyaltySystem.Api.Features.EventProcessing;
using LoyaltySystem.Configuration;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddStageConfig();

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider, LoyaltySystem.Api.Infrastructure.CurrentSystemProvider>();
builder.Services.AddScoped<LoyaltySystem.Api.Infrastructure.IAdminPrincipalAccessor, LoyaltySystem.Api.Infrastructure.AdminPrincipalAccessor>();
builder.Services.AddDataProtection();
builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();

// Add DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Application Services
builder.Services.AddScoped<ILoyaltyEventService, LoyaltyEventService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Accounts.IAccountService, LoyaltySystem.Api.Features.Accounts.AccountService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Rewards.IRewardService, LoyaltySystem.Api.Features.Rewards.RewardService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Redemptions.IRedemptionService, LoyaltySystem.Api.Features.Redemptions.RedemptionService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Systems.ISystemService, LoyaltySystem.Api.Features.Systems.SystemService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminService, LoyaltySystem.Api.Features.Admin.AdminService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminAuthService, LoyaltySystem.Api.Features.Admin.AdminAuthService>();
builder.Services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminTokenService, LoyaltySystem.Api.Features.Admin.AdminTokenService>();

// Add CORS policy for Blazor App
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.OperationFilter<LoyaltySystem.Api.Infrastructure.SystemIdHeaderFilter>();
});

var app = builder.Build();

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

app.UseCors("AllowAll");

app.UseAuthorization();
app.UseMiddleware<LoyaltySystem.Api.Infrastructure.AdminApiAuthorizationMiddleware>();

app.MapControllers();

app.Run();
