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

public partial class PointRuleService
{
    public async Task<bool> DeleteRuleAsync(int ruleId, string systemId)
    {
        var rule = await _dbContext.LoyaltyRules
            .FirstOrDefaultAsync(candidate => candidate.Id == ruleId && candidate.SystemId == systemId);
        if (rule == null)
        {
            return false;
        }

        rule.Status = "Archived";
        rule.IsActive = false;
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
