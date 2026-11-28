using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemService
{
    public async Task<List<SystemDto>> GetSystemsAsync()
    {
        return await _dbContext.LoyaltySystems
            .Select(s => new SystemDto
            {
                SystemId = s.SystemId,
                DisplayName = s.DisplayName,
                ApiKey = s.ApiKey,
                CreatedAt = s.CreatedAt,
                LastApiKeyRotatedAt = s.LastApiKeyRotatedAt
            })
            .ToListAsync();
    }

    public async Task<PagedResult<SystemDto>> GetSystemsPagedAsync(SystemSearchFilterDto filter)
    {
        if (filter.Page < 1) filter.Page = 1;
        if (filter.PageSize < 1) filter.PageSize = 10;

        var query = _dbContext.LoyaltySystems.AsQueryable();

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query = query.Where(s => s.SystemId.Contains(filter.SearchTerm) || s.DisplayName.Contains(filter.SearchTerm));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(s => new SystemDto
            {
                SystemId = s.SystemId,
                DisplayName = s.DisplayName,
                ApiKey = s.ApiKey,
                CreatedAt = s.CreatedAt,
                LastApiKeyRotatedAt = s.LastApiKeyRotatedAt
            })
            .ToListAsync();

        return new PagedResult<SystemDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
