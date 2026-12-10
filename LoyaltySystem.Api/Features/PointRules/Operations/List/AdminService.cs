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
    public async Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null)
    {
        return await _dbContext.LoyaltyRules
            .Where(r => string.IsNullOrEmpty(systemId) || r.SystemId == systemId)
            .OrderByDescending(r => r.Id)
            .Select(RuleProjection)
            .ToListAsync();
    }

    public async Task<PagedResult<AdminRuleDto>> GetRulesPagedAsync(RuleSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyRules.AsQueryable();

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(r => r.SystemId == filter.SystemId);
        }

        if (!string.IsNullOrEmpty(filter.EventKey))
        {
            query = query.Where(r => r.EventKey.Contains(filter.EventKey));
        }

        if (!string.IsNullOrEmpty(filter.Status))
        {
            query = query.Where(r => r.Status == filter.Status);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(RuleProjection)
            .ToListAsync();

        return new PagedResult<AdminRuleDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
