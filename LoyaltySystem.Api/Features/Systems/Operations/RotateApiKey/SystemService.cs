using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemService
{
    public async Task<RotateApiKeyResponse?> RotateApiKeyAsync(string systemId)
    {
        var system = await _dbContext.LoyaltySystems.FindAsync(systemId);
        if (system == null)
        {
            return null;
        }

        system.ApiKey = Guid.NewGuid();
        system.LastApiKeyRotatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        return new RotateApiKeyResponse
        {
            SystemId = system.SystemId,
            ApiKey = system.ApiKey,
            LastRotated = system.LastApiKeyRotatedAt
        };
    }
}
