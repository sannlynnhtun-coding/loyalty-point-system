using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;
public interface IPointRuleService
{
    Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null);
    Task<PagedResult<AdminRuleDto>> GetRulesPagedAsync(RuleSearchFilterDto filter);
    Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto);
    Task<bool> UpdateRuleAsync(int ruleId, string systemId, UpdateRuleDto dto);
    Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string? defaultSystemId = null);
    Task<bool> DeleteRuleAsync(int ruleId, string systemId);

}
public partial class PointRuleService : IPointRuleService
{
 private readonly AppDbContext _dbContext;
 public PointRuleService(AppDbContext dbContext) { _dbContext = dbContext; }


    private static readonly Expression<Func<LoyaltyRule, AdminRuleDto>> RuleProjection = r => new AdminRuleDto
    {
        Id = r.Id,
        SystemId = r.SystemId ?? string.Empty,
        EventKey = r.EventKey,
        CalculationType = r.CalculationType,
        Value = r.Value,
        IsActive = r.IsActive ?? false,
        Status = string.IsNullOrWhiteSpace(r.Status) ? "Draft" : r.Status!,
        PublishedAt = r.PublishedAt
    };


    private async Task ArchiveOtherPublishedRulesAsync(LoyaltyRule publishedRule)
    {
        var siblings = await _dbContext.LoyaltyRules
            .Where(x =>
                x.Id != publishedRule.Id &&
                x.SystemId == publishedRule.SystemId &&
                x.EventKey == publishedRule.EventKey &&
                x.Status == "Published")
            .ToListAsync();

        if (!siblings.Any())
        {
            return;
        }

        foreach (var sibling in siblings)
        {
            sibling.Status = "Archived";
            sibling.IsActive = false;
        }

        await _dbContext.SaveChangesAsync();
    }


    private static string NormalizeRuleStatus(string? requestedStatus, string defaultStatus)
    {
        if (string.IsNullOrWhiteSpace(requestedStatus))
        {
            return defaultStatus;
        }

        if (requestedStatus.Equals("Published", StringComparison.OrdinalIgnoreCase))
        {
            return "Published";
        }

        if (requestedStatus.Equals("Archived", StringComparison.OrdinalIgnoreCase))
        {
            return "Archived";
        }

        return "Draft";
    }

}
