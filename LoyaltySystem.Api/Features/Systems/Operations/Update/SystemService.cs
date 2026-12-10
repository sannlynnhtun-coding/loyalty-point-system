using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemService
{
    public async Task<bool> UpdateSystemAsync(string systemId, UpdateSystemRequest request)
    {
        var system = await _dbContext.LoyaltySystems.FindAsync(systemId);
        if (system == null) return false;

        system.DisplayName = request.DisplayName;
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
