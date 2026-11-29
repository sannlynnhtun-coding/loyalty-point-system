namespace LoyaltySystem.Api.Infrastructure;

internal static class DemoData
{
    private static readonly string[] StaffPermissions =
    [
        "accounts.GetAccountById",
        "accounts.GetAccountHistory",
        "accounts.GetAccounts",
        "admin.CheckBalances",
        "admin.GetDailyReport",
        "admin.GetDashboardInsights",
        "admin.GetDashboardStats",
        "admin.GetPendingRedemptions",
        "admin.GetRedemptionHistory",
        "admin.GetRules",
        "admin.GetRulesPaged",
        "admin.Logout",
        "admin.Me",
        "admin.QuickLookup",
        "admin.SearchLedger",
        "admin.SearchLedgerPaged",
        "admin.UpdateRedemptionStatus",
        "rewards.GetRewardById",
        "rewards.GetRewards",
        "systems.GetSystems",
    ];

    private static readonly string[] ManagerPermissions =
    [
        "accounts.CreateAccount",
        "accounts.DeleteAccount",
        "accounts.UpdateAccount",
        "admin.AdjustPoints",
        "admin.AdjustRewardStock",
        "admin.CreateRule",
        "admin.DeleteRule",
        "admin.PublishRule",
        "admin.RepairBalances",
        "admin.RunReconciliation",
        "admin.UpdateRule",
        "rewards.CreateReward",
        "rewards.DeleteReward",
        "rewards.UpdateReward",
    ];

    private static readonly string[] AdminPermissions =
    [
        "admin.RotateApiKey",
        "rbac.Manage",
        "sandbox.Use",
        "systems.CreateSystem",
        "systems.DeleteSystem",
        "systems.GetSystemsPaged",
        "systems.UpdateSystem",
        "systems.ViewCredentials",
    ];

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<AdminUser> passwordHasher)
    {
        #region Create the default roles and demo admin once

        await using var transaction = await db.Database.BeginTransactionAsync();
        var rolesExist = await db.AdminRoles.AnyAsync();
        if (rolesExist)
            return;

        var roles = new Dictionary<string, IEnumerable<string>>
        {
            ["Staff"] = StaffPermissions,
            ["Manager"] = StaffPermissions.Concat(ManagerPermissions),
            ["Admin"] = StaffPermissions.Concat(ManagerPermissions).Concat(AdminPermissions)
        };
        db.AdminRoles.AddRange(roles.Keys.Select(name => new AdminRole { Name = name }));
        db.AdminPermissions.AddRange(roles["Admin"].Select(name => new AdminPermission { Name = name }));
        db.AdminRolePermissions.AddRange(roles.SelectMany(role => role.Value.Select(permission =>
            new AdminRolePermission { RoleName = role.Key, PermissionName = permission })));

        var admin = new AdminUser
        {
            Username = "loyalty_admin",
            Role = "Admin",
            IsActive = true
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@12345!");
        db.AdminUsers.Add(admin);

        #endregion

        #region Seed a sample loyalty program and commit all demo data

        var system = new LoyaltySystem.Database.AppDbContextModels.LoyaltySystem
        {
            SystemId = "demo",
            DisplayName = "Demo Coffee Shop"
        };
        var now = DateTime.UtcNow;
        var account = new LoyaltyAccount
        {
            System = system,
            ExternalUserId = "demo-customer",
            FullName = "Demo Customer",
            CurrentBalance = 150,
            LifetimePoints = 150,
            UpdatedAt = now
        };
        db.LoyaltyLedgers.Add(new LoyaltyLedger
        {
            Account = account,
            EventKey = "PURCHASE",
            ReferenceId = "demo-purchase",
            Description = "Opening demo points",
            PointDelta = 150,
            RemainingPoints = 150,
            CreatedAt = now
        });
        db.LoyaltyRules.Add(new LoyaltyRule
        {
            System = system,
            EventKey = "PURCHASE",
            CalculationType = "Flat",
            Value = 10m,
            Status = "Published",
            PublishedAt = now
        });
        db.LoyaltyRewards.Add(new LoyaltyReward
        {
            System = system,
            Name = "Free Coffee",
            PointCost = 50,
            StockQuantity = 10
        });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        #endregion
    }
}
