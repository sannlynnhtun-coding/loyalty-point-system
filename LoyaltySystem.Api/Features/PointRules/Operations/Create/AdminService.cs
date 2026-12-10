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
    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto)
    {
        var systemId = (dto.SystemId ?? string.Empty).Trim();
        if (!await _dbContext.LoyaltySystems.AnyAsync(system => system.SystemId == systemId))
        {
            throw new InvalidOperationException("Selected system does not exist.");
        }

        var status = NormalizeRuleStatus(dto.Status, defaultStatus: "Draft");
        var initialStatus = status == "Published" ? "Draft" : status;
        var newRule = new LoyaltyRule
        {
            SystemId = systemId,
            EventKey = dto.EventKey.Trim(),
            CalculationType = dto.CalculationType,
            Value = dto.Value,
            IsActive = initialStatus == "Published",
            Status = initialStatus,
            PublishedAt = initialStatus == "Published" ? DateTime.UtcNow : null
        };

        _dbContext.LoyaltyRules.Add(newRule);
        await _dbContext.SaveChangesAsync();

        if (status == "Published")
        {
            return await PublishRuleAsync(newRule.Id, systemId);
        }

        return await _dbContext.LoyaltyRules
            .Where(x => x.Id == newRule.Id)
            .Select(RuleProjection)
            .FirstOrDefaultAsync();
    }
}
