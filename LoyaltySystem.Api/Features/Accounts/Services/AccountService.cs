using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public interface IAccountService
{
    Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId);
    Task<List<AccountHistoryDto>> GetAccountHistoryAsync(string accountIdOrExternalId, string? systemId = null);
    
    // CRUD + Pagination
    Task<PagedResult<AccountDto>> GetAccountsAsync(AccountSearchFilterDto filter);
    Task<AccountDto?> GetAccountByIdAsync(Guid id, string systemId);
    Task<AccountDto> CreateAccountAsync(string systemId, CreateAccountDto dto);
    Task<bool> UpdateAccountAsync(Guid id, string systemId, UpdateAccountDto dto);
    Task<bool> DeleteAccountAsync(Guid id, string systemId);

    Task<QuickLookupResponse?> QuickLookupAsync(QuickLookupQuery query, string? defaultSystemId = null);


    Task<PointAdjustmentResponse> AdjustPointsAsync(PointAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null);

}

public partial class AccountService : IAccountService
{
    private readonly AppDbContext _dbContext;

    public AccountService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
}
