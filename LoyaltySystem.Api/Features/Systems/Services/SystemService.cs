using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Systems;

public interface ISystemService
{
    Task<List<SystemDto>> GetSystemsAsync();
    Task<PagedResult<SystemDto>> GetSystemsPagedAsync(SystemSearchFilterDto filter);
    Task<SystemDto?> CreateSystemAsync(CreateSystemRequest request);
    Task<bool> UpdateSystemAsync(string systemId, UpdateSystemRequest request);
    Task<bool> SystemExistsAsync(string systemId);
    Task<bool> DeleteSystemAsync(string systemId);

    Task<RotateApiKeyResponse?> RotateApiKeyAsync(string systemId);

}

public partial class SystemService : ISystemService
{
    private readonly AppDbContext _dbContext;

    public SystemService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> SystemExistsAsync(string systemId)
    {
        var system = await _dbContext.LoyaltySystems.FindAsync(systemId);
        return system != null;
    }
}
