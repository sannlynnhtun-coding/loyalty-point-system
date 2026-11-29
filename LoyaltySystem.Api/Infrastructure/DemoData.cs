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
        #region Seed only missing demo data

        await using var transaction = await db.Database.BeginTransactionAsync();
        var rolesExist = await db.AdminRoles.AnyAsync();
        var systemsExist = await db.LoyaltySystems.AnyAsync();

        if (rolesExist && systemsExist)
            return;

        if (!rolesExist)
        {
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

            var adminsExist = await db.AdminUsers.AnyAsync();
            if (!adminsExist)
            {
                var admin = new AdminUser
                {
                    Username = "loyalty_admin",
                    Role = "Admin",
                    IsActive = true
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@12345!");
                db.AdminUsers.Add(admin);
            }
        }

        if (!systemsExist)
            db.LoyaltySystems.Add(CreateCoffeeShop(DateTime.UtcNow));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        #endregion
    }

    private static LoyaltySystem.Database.AppDbContextModels.LoyaltySystem CreateCoffeeShop(DateTime now)
    {
        #region Create the shop, purchase rule, and reward catalog

        var system = new LoyaltySystem.Database.AppDbContextModels.LoyaltySystem
        {
            SystemId = "demo",
            DisplayName = "Demo Coffee Shop",
            CreatedAt = now.AddDays(-30)
        };
        system.LoyaltyRules.Add(new LoyaltyRule
        {
            EventKey = "PURCHASE",
            CalculationType = "Flat",
            Value = 10m,
            IsActive = true,
            Status = "Published",
            PublishedAt = system.CreatedAt
        });

        var coffee = AddReward(system, "Free Coffee", "Any regular hot coffee", 50, 16);
        var croissant = AddReward(system, "Butter Croissant", "One freshly baked croissant", 40, 3);
        var coldBrew = AddReward(system, "Cold Brew", "One bottle of house cold brew", 60, 10);
        var sampler = AddReward(system, "Coffee Tasting Flight", "Three small pours from the seasonal menu", 80, 1);
        AddReward(system, "Bag of House Blend", "A 250 g bag of whole beans", 120, 8);

        #endregion

        #region Add fictional customers, purchase history, and claims

        var maya = AddCustomer(system, "demo-customer", "Maya Chen", "maya@example.com", 15, now.AddHours(-6));
        var theo = AddCustomer(system, "demo-theo", "Theo Brooks", "theo@example.com", 9, now.AddDays(-3));
        var leila = AddCustomer(system, "demo-leila", "Leila Morgan", "leila@example.com", 12, now.AddDays(-2));
        var ari = AddCustomer(system, "demo-ari", "Ari Patel", "ari@example.com", 11, now.AddDays(-1));
        AddCustomer(system, "demo-sofia", "Sofia Reyes", "sofia@example.com", 3, now.AddHours(-2));
        var noah = AddCustomer(system, "demo-noah", "Noah Tan", "noah@example.com", 5, now.AddHours(-8));

        AddClaim(maya, coffee, now.AddHours(-4));
        AddClaim(theo, croissant, now.AddDays(-2), "Fulfilled", now.AddDays(-2).AddMinutes(15));
        AddClaim(leila, coldBrew, now.AddDays(-1), "Cancelled", now.AddDays(-1).AddMinutes(20));
        AddClaim(ari, sampler, now.AddHours(-3));
        AddClaim(noah, coffee, now.AddHours(-5), "Fulfilled", now.AddHours(-5).AddMinutes(10));

        #endregion

        return system;
    }

    private static LoyaltyReward AddReward(
        LoyaltySystem.Database.AppDbContextModels.LoyaltySystem system,
        string name,
        string description,
        int cost,
        int stock)
    {
        var reward = new LoyaltyReward
        {
            Name = name,
            Description = description,
            PointCost = cost,
            StockQuantity = stock,
            IsActive = true
        };
        system.LoyaltyRewards.Add(reward);

        return reward;
    }

    private static LoyaltyAccount AddCustomer(
        LoyaltySystem.Database.AppDbContextModels.LoyaltySystem system,
        string externalUserId,
        string name,
        string email,
        int purchaseCount,
        DateTime lastPurchase)
    {
        #region Create a customer with ten points per purchase

        const int pointsPerPurchase = 10;
        var totalPoints = purchaseCount * pointsPerPurchase;
        var account = new LoyaltyAccount
        {
            ExternalUserId = externalUserId,
            FullName = name,
            Email = email,
            CurrentBalance = totalPoints,
            LifetimePoints = totalPoints,
            UpdatedAt = lastPurchase
        };

        string[] orders = ["Latte and banana bread", "Flat white", "Pour-over and blueberry muffin"];
        for (var index = 0; index < purchaseCount; index++)
        {
            var purchasedAt = lastPurchase.AddDays(index - purchaseCount + 1);
            account.LoyaltyLedgers.Add(new LoyaltyLedger
            {
                EventKey = "PURCHASE",
                ReferenceId = $"order-{externalUserId}-{index + 1:D2}",
                Description = orders[index % orders.Length],
                PointDelta = pointsPerPurchase,
                RemainingPoints = pointsPerPurchase,
                CreatedAt = purchasedAt,
                ExpiryDate = purchasedAt.AddYears(1)
            });
        }

        system.LoyaltyAccounts.Add(account);

        #endregion

        return account;
    }

    private static void AddClaim(
        LoyaltyAccount account,
        LoyaltyReward reward,
        DateTime claimedAt,
        string status = "Pending",
        DateTime? handledAt = null)
    {
        #region Reserve stock and deduct points from the oldest earnings first

        var claim = new LoyaltyRedemption
        {
            Id = Guid.NewGuid(),
            Reward = reward,
            Status = status,
            RedeemedAt = claimedAt,
            Notes = "Requested for counter pickup",
            HandledBy = handledAt.HasValue ? "loyalty_admin" : null,
            HandledAt = handledAt
        };
        account.LoyaltyRedemptions.Add(claim);

        var pointsToDeduct = reward.PointCost;
        foreach (var earning in account.LoyaltyLedgers.OrderBy(entry => entry.ExpiryDate))
        {
            var deducted = Math.Min(earning.RemainingPoints ?? 0, pointsToDeduct);
            earning.RemainingPoints -= deducted;
            pointsToDeduct -= deducted;

            if (pointsToDeduct == 0)
                break;
        }

        account.CurrentBalance -= reward.PointCost;
        account.UpdatedAt = handledAt ?? claimedAt;
        reward.StockQuantity--;
        account.LoyaltyLedgers.Add(new LoyaltyLedger
        {
            EventKey = "REDEEM",
            ReferenceId = claim.Id.ToString(),
            Description = $"Claimed reward: {reward.Name}",
            PointDelta = -reward.PointCost,
            RemainingPoints = 0,
            CreatedAt = claimedAt
        });

        #endregion

        #region Record a completed pickup or refund a cancelled claim

        if (status == "Fulfilled")
            claim.StaffNote = "Picked up at the counter";

        if (status == "Cancelled" && handledAt is { } cancelledAt)
        {
            claim.CancelReason = "Customer requested cancellation before pickup";
            reward.StockQuantity++;
            account.CurrentBalance += reward.PointCost;
            account.LoyaltyLedgers.Add(new LoyaltyLedger
            {
                EventKey = "REDEEM_CANCELLED",
                ReferenceId = claim.Id.ToString(),
                Description = $"Refunded points for cancelled reward claim: {reward.Name}",
                PointDelta = reward.PointCost,
                RemainingPoints = reward.PointCost,
                CreatedAt = cancelledAt,
                ExpiryDate = cancelledAt.AddYears(1)
            });
        }

        #endregion
    }
}
