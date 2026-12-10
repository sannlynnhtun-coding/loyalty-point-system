using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;
public interface IReconciliationService
{
    Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false);

}
public partial class ReconciliationService : IReconciliationService
{
 private readonly AppDbContext _dbContext;
 public ReconciliationService(AppDbContext dbContext) { _dbContext = dbContext; }

}
