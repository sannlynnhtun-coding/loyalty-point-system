using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public interface IRewardService
{
    Task<List<RewardDto>> GetActiveRewardsAsync(string systemId);
    
    // CRUD + Pagination
    Task<PagedResult<RewardDto>> GetRewardsAsync(RewardSearchFilterDto filter);
    Task<RewardDto?> GetRewardByIdAsync(Guid id, string systemId);
    Task<RewardDto> CreateRewardAsync(string systemId, CreateRewardDto dto);
    Task<bool> UpdateRewardAsync(Guid id, string systemId, UpdateRewardDto dto);
    Task<bool> DeleteRewardAsync(Guid id, string systemId);

    Task<RewardStockAdjustmentResponse> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null);

}

public partial class RewardService : IRewardService
{
    private readonly AppDbContext _dbContext;

    public RewardService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
}
