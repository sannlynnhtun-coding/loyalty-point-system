using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Features.Redemptions;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Tenant = LoyaltySystem.Database.AppDbContextModels.LoyaltySystem;

internal static class RewardWorkflowChecks
{
    internal static async Task RunAsync(
        Func<AppDbContext> context,
        Action<bool, string> check,
        CancellationToken cancellationToken)
    {
        #region Seed a customer and reward in the isolated database

        const string systemId = "reward-check";
        const string externalUserId = "test-customer";
        var accountId = Guid.NewGuid();
        var rewardId = Guid.NewGuid();

        await using (var seed = context())
        {
            seed.LoyaltySystems.Add(new Tenant
            {
                SystemId = systemId,
                DisplayName = "Reward workflow checks"
            });

            seed.LoyaltyAccounts.Add(new LoyaltyAccount
            {
                Id = accountId,
                SystemId = systemId,
                ExternalUserId = externalUserId,
                CurrentBalance = 300
            });

            seed.LoyaltyRewards.Add(new LoyaltyReward
            {
                Id = rewardId,
                SystemId = systemId,
                Name = "Test reward",
                PointCost = 100,
                StockQuantity = 3,
                IsActive = true
            });

            seed.LoyaltyLedgers.Add(new LoyaltyLedger
            {
                AccountId = accountId,
                EventKey = "TEST_EARN",
                PointDelta = 300,
                RemainingPoints = 300
            });

            await seed.SaveChangesAsync(cancellationToken);
        }

        #endregion

        #region Replay the claim and raise the reward price

        var request = new RedemptionClaimRequest
        {
            ExternalUserId = externalUserId,
            RewardId = rewardId,
            ReferenceId = "checkout-123"
        };

        async Task<bool> Claim()
        {
            await using var db = context();
            var rewards = new RedemptionService(db, NullLogger<RedemptionService>.Instance);
            var result = await rewards.ClaimRewardAsync(systemId, request, cancellationToken);

            return result.Error is null && result.Value;
        }

        var claimed = await Claim();
        var replayed = await Claim();
        check(claimed && replayed, "A repeated reward claim returns the same success");

        Guid claimId;
        await using (var db = context())
        {
            var claim = await db.LoyaltyRedemptions.SingleAsync(r => r.AccountId == accountId, cancellationToken);
            var reward = await db.LoyaltyRewards.SingleAsync(r => r.Id == rewardId, cancellationToken);
            var account = await db.LoyaltyAccounts.SingleAsync(a => a.Id == accountId, cancellationToken);
            claimId = claim.Id;

            check(reward.StockQuantity == 2 && account.CurrentBalance == 200,
                "A repeated claim reduces stock and points exactly once");

            reward.PointCost = 150;
            await db.SaveChangesAsync(cancellationToken);
        }

        #endregion

        #region Cancel and verify the original point cost was restored

        await using (var db = context())
        {
            var admin = new RedemptionService(db, NullLogger<RedemptionService>.Instance);
            var pending = await admin.GetPendingRedemptionsPagedAsync(new PendingRedemptionSearchFilterDto
            {
                SystemId = systemId
            });

            check(pending.Items.Single().PointCost == 100, "Pending claims display the price paid at claim time");

            var cancelled = await admin.UpdateRedemptionStatusAsync(
                claimId,
                systemId,
                "Cancelled",
                "test-staff",
                null,
                "Test cancellation",
                cancellationToken);

            check(cancelled.Error is null, "A pending reward claim can be cancelled");
        }

        var closedReplay = await Claim();
        check(closedReplay, "Replaying a cancelled claim does not create another claim");

        await using var read = context();
        var updated = await read.LoyaltyAccounts.SingleAsync(a => a.Id == accountId, cancellationToken);
        var restocked = await read.LoyaltyRewards.SingleAsync(r => r.Id == rewardId, cancellationToken);
        var refund = await read.LoyaltyLedgers.SingleAsync(
            l => l.AccountId == accountId && l.EventKey == "REDEEM_CANCELLED",
            cancellationToken);

        check(updated.CurrentBalance == 300 && refund.PointDelta == 100 && restocked.StockQuantity == 3,
            "Cancellation refunds the original 100 points and restores stock after a price change");

        #endregion
    }
}
