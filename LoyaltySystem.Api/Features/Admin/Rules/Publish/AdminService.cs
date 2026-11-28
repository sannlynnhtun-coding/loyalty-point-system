using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminService
{
    public async Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string? defaultSystemId = null)
    {
        var rule = await _dbContext.LoyaltyRules.FirstOrDefaultAsync(x => x.Id == ruleId);
        if (rule == null)
        {
            return null;
        }

        var scopeSystemId = rule.SystemId ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(defaultSystemId) && !string.Equals(rule.SystemId, defaultSystemId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Rule does not belong to selected system.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var targetEventKey = rule.EventKey;

        var existingPublished = await _dbContext.LoyaltyRules
            .Where(x => x.Id != rule.Id && x.SystemId == scopeSystemId && x.EventKey == targetEventKey && x.Status == "Published")
            .ToListAsync();

        foreach (var current in existingPublished)
        {
            current.Status = "Archived";
            current.IsActive = false;
        }

        rule.Status = "Published";
        rule.IsActive = true;
        rule.PublishedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return await _dbContext.LoyaltyRules
            .Where(x => x.Id == rule.Id)
            .Select(RuleProjection)
            .FirstOrDefaultAsync();
    }
}
