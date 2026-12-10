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
    public async Task<bool> UpdateRuleAsync(int ruleId, string systemId, UpdateRuleDto dto)
    {
        var rule = await _dbContext.LoyaltyRules
            .FirstOrDefaultAsync(candidate => candidate.Id == ruleId && candidate.SystemId == systemId);
        if (rule == null)
        {
            return false;
        }

        if (!string.Equals(dto.SystemId?.Trim(), systemId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Rules cannot be moved between systems.");
        }

        rule.EventKey = dto.EventKey.Trim();
        rule.CalculationType = dto.CalculationType;
        rule.Value = dto.Value;

        var requestedStatus = NormalizeRuleStatus(dto.Status, dto.IsActive ? "Published" : "Draft");
        if (requestedStatus == "Published")
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            var siblings = await _dbContext.LoyaltyRules
                .Where(x =>
                    x.Id != rule.Id &&
                    x.SystemId == rule.SystemId &&
                    x.EventKey == rule.EventKey &&
                    x.Status == "Published")
                .ToListAsync();

            foreach (var sibling in siblings)
            {
                sibling.Status = "Archived";
                sibling.IsActive = false;
            }

            rule.Status = "Published";
            rule.IsActive = true;
            rule.PublishedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }

        rule.Status = requestedStatus;
        rule.IsActive = false;
        if (requestedStatus != "Published")
        {
            rule.PublishedAt = null;
        }

        await _dbContext.SaveChangesAsync();
        return true;
    }
}
