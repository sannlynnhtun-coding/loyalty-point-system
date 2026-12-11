using LoyaltySystem.Api.Features.Accounts;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Features.EventProcessing;
using LoyaltySystem.Api.Features.Rewards;
using LoyaltySystem.Api.Features.Systems;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

internal static class FeatureServiceChecks
{
    internal static async Task RunAsync(Func<AppDbContext> context, Action<bool, string> check)
    {
        const string systemId = "feature-service-check";
        await using var db = context();
        var systems = new SystemService(db);
        await systems.CreateSystemAsync(new CreateSystemRequest { SystemId = systemId, DisplayName = "Synthetic feature checks" });
        var accounts = new AccountService(db);
        var account = await accounts.CreateAccountAsync(systemId, new CreateAccountDto { ExternalUserId = "feature-customer", FullName = "Synthetic Customer", Mobile = "09912345678" });
        var legacyAccount = await db.LoyaltyAccounts.SingleAsync(row => row.Id == account.Id);
        legacyAccount.Tier = "Legacy Gold";
        await db.SaveChangesAsync();
        await accounts.UpdateAccountAsync(account.Id, systemId, new UpdateAccountDto { FullName = "Updated Customer", Mobile = "09912345678" });
        await db.Entry(legacyAccount).ReloadAsync();
        check(legacyAccount.Tier == "Legacy Gold" && legacyAccount.FullName == "Updated Customer", "Customer edit preserves unused legacy tier data");
        var rules = new PointRuleService(db);
        var rule = await rules.CreateRuleAsync(new AdminRuleDto { SystemId = systemId, EventKey = "FEATURE_PURCHASE", CalculationType = "Ratio", Value = 5 });
        await rules.PublishRuleAsync(rule!.Id, systemId);
        var events = new LoyaltyEventService(db, NullLogger<LoyaltyEventService>.Instance);
        var awarded = await events.ProcessEventAsync(systemId, new EventProcessRequest { ExternalUserId = "feature-customer", EventKey = "FEATURE_PURCHASE", EventValue = 250, ReferenceId = "feature-order" }, default);
        check(awarded.Error is null && awarded.Value == 50, "Canonical rule/event services award the same ratio points");
        var actor = new AdminPrincipalContext { UserId = await db.AdminUsers.Select(user => user.Id).FirstAsync(), Username = "synthetic", Role = "Admin" };
        var adjusted = await accounts.AdjustPointsAsync(new PointAdjustmentRequest { ExternalUserId = "feature-customer", SystemId = systemId, AdjustmentType = "Add", Points = 10, Reason = "Synthetic check" }, actor);
        check(adjusted.NewBalance == 60, "Account service preserves manual adjustment balance");
        var rewards = new RewardService(db);
        var reward = await rewards.CreateRewardAsync(systemId, new CreateRewardDto { Name = "Synthetic reward", PointCost = 10, StockQuantity = 1 });
        var stock = await rewards.AdjustRewardStockAsync(reward.Id, new RewardStockAdjustmentRequest { Quantity = 2, Reason = "Synthetic restock" }, actor, systemId);
        check(stock.NewStock == 3, "Reward service preserves stock adjustment");
        var lookup = await accounts.QuickLookupAsync(new QuickLookupQuery { ExternalUserId = "feature-customer" }, systemId);
        check(lookup?.AccountId == account.Id && lookup.CurrentBalance == 60 && lookup.RecentPointHistory.Count == 2, "Account quick lookup keeps shared ledger/claim projection behavior");
        check((await new LedgerQueryService(db).SearchLedgerAsync("feature-customer", systemId)).Count == 2, "Ledger service preserves account history query");
        _ = await new DashboardQueryService(db).GetDashboardStatsAsync(systemId);
        _ = await new DashboardQueryService(db).GetDashboardInsightsAsync(systemId);
        _ = await new ReportService(db).GetDailyReportAsync(DateTime.UtcNow, systemId);
        var reconciliation = await new ReconciliationService(db).RunReconciliationAsync(systemId);
        check(reconciliation.All(row => row.Difference == 0), "Query services preserve a balanced ledger");
        var key = await systems.RotateApiKeyAsync(systemId);
        check(key is not null && key.ApiKey != Guid.Empty, "System service rotates integration key");
    }
}
