using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;
public interface IDashboardQueryService
{
    Task<DashboardStatsResponse> GetDashboardStatsAsync(string? systemId = null);
    Task<DashboardInsightsResponse> GetDashboardInsightsAsync(string? systemId = null, int days = 7);

}
public partial class DashboardQueryService : IDashboardQueryService
{
 private readonly AppDbContext _dbContext;
 public DashboardQueryService(AppDbContext dbContext) { _dbContext = dbContext; }

}
