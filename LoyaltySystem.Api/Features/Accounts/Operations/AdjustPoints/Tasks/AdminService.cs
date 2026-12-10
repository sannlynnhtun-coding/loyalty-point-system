using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    private async Task<LoyaltyAccount?> FindAccountForAdjustmentAsync(string? systemId, string externalUserId)
    {
        var query = _dbContext.LoyaltyAccounts.Where(x => x.ExternalUserId == externalUserId);

        if (!string.IsNullOrWhiteSpace(systemId))
        {
            query = query.Where(x => x.SystemId == systemId);
        }

        return await query.OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync();
    }
}
