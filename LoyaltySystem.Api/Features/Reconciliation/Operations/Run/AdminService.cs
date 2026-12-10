using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class ReconciliationService
{
    public async Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false)
    {
        var accountQuery = _dbContext.LoyaltyAccounts
            .Where(account => account.System != null);

        if (!string.IsNullOrWhiteSpace(systemId))
        {
            accountQuery = accountQuery.Where(account => account.SystemId == systemId);
        }

        await using var transaction = autoRepair
            ? await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable)
            : null;

        var rows = await accountQuery
            .Select(account => new
            {
                Account = account,
                SystemName = account.System!.DisplayName,
                SystemId = account.SystemId!,
                StoredBalance = account.CurrentBalance ?? 0,
                LedgerBalance = account.LoyaltyLedgers.Sum(ledger => (int?)ledger.PointDelta) ?? 0
            })
            .OrderBy(row => row.SystemId)
            .ThenBy(row => row.Account.ExternalUserId)
            .ToListAsync();

        var results = rows
            .Select(row => new ReconciliationReportDto
            {
                SystemName = row.SystemName,
                SystemId = row.SystemId,
                ExternalUserId = row.Account.ExternalUserId,
                StoredBalance = row.StoredBalance,
                LedgerBalance = row.LedgerBalance,
                Difference = row.StoredBalance - row.LedgerBalance,
                Status = row.StoredBalance == row.LedgerBalance ? "Balanced" : "Mismatch"
            })
            .ToList();

        if (autoRepair)
        {
            var repairedAt = DateTime.UtcNow;

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                if (row.StoredBalance == row.LedgerBalance)
                {
                    continue;
                }

                row.Account.CurrentBalance = row.LedgerBalance;
                row.Account.UpdatedAt = repairedAt;
                _dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
                {
                    AccountId = row.Account.Id,
                    PointDelta = 0,
                    EventKey = "SYSTEM_RECONCILE",
                    Description = "Balance repaired from ledger total."
                });

                results[index].StoredBalance = row.LedgerBalance;
                results[index].Difference = 0;
                results[index].Status = "Repaired";
            }

            await _dbContext.SaveChangesAsync();
            await transaction!.CommitAsync();
        }

        return results;
    }
}
