using LoyaltySystem.Api.Features.EventProcessing;

namespace LoyaltySystem.Api;

public static class FeatureManager
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        #region Register loyalty program services

        services.AddScoped<ILoyaltyEventService, LoyaltyEventService>();
        services.AddScoped<LoyaltySystem.Api.Features.Accounts.IAccountService, LoyaltySystem.Api.Features.Accounts.AccountService>();
        services.AddScoped<LoyaltySystem.Api.Features.Rewards.IRewardService, LoyaltySystem.Api.Features.Rewards.RewardService>();
        services.AddScoped<LoyaltySystem.Api.Features.Redemptions.IRedemptionService, LoyaltySystem.Api.Features.Redemptions.RedemptionService>();
        services.AddScoped<LoyaltySystem.Api.Features.Systems.ISystemService, LoyaltySystem.Api.Features.Systems.SystemService>();

        #endregion

        #region Register admin operations and authentication

        services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminService, LoyaltySystem.Api.Features.Admin.AdminService>();
        services.AddScoped<LoyaltySystem.Api.Features.Admin.IAdminAuthService, LoyaltySystem.Api.Features.Admin.AdminAuthService>();
        services.AddSingleton<LoyaltySystem.Api.Features.Admin.IAdminTokenService, LoyaltySystem.Api.Features.Admin.AdminTokenService>();

        #endregion

        services.AddScoped<LoyaltySystem.Api.Features.Admin.IDashboardQueryService, LoyaltySystem.Api.Features.Admin.DashboardQueryService>();
        services.AddScoped<LoyaltySystem.Api.Features.Admin.IReportService, LoyaltySystem.Api.Features.Admin.ReportService>();
        services.AddScoped<LoyaltySystem.Api.Features.Admin.ILedgerQueryService, LoyaltySystem.Api.Features.Admin.LedgerQueryService>();
        services.AddScoped<LoyaltySystem.Api.Features.Admin.IReconciliationService, LoyaltySystem.Api.Features.Admin.ReconciliationService>();
        services.AddScoped<LoyaltySystem.Api.Features.Admin.IPointRuleService, LoyaltySystem.Api.Features.Admin.PointRuleService>();
        services.AddScoped<LoyaltySystem.Api.Features.Admin.IRbacService, LoyaltySystem.Api.Features.Admin.RbacService>();
        return services;
    }
}
