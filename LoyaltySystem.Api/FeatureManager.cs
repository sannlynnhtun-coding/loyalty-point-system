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

        return services;
    }
}
