using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;
public interface IReportService
{
    Task<DailyReportResponse> GetDailyReportAsync(DateTime? date, string? systemId = null, int lowStockThreshold = 5);

}
public partial class ReportService : IReportService
{
 private readonly AppDbContext _dbContext;
 public ReportService(AppDbContext dbContext) { _dbContext = dbContext; }

}
