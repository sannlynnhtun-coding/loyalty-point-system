using LoyaltySystem.Api.Models;
using LoyaltySystem.Api.Services;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class LoyaltyControllers : ControllerBase
{
    private readonly ILoyaltyEventService _eventService;
    private readonly AppDbContext _dbContext;

    public LoyaltyControllers(ILoyaltyEventService eventService, AppDbContext dbContext)
    {
        _eventService = eventService;
        _dbContext = dbContext;
    }

    [HttpPost("events/process")]
    public async Task<IActionResult> ProcessEvent([FromBody] EventProcessRequest req, [FromHeader(Name = "x-system-id")] string systemId)
    {
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        try
        {
            var newBalance = await _eventService.ProcessEventAsync(systemId, req.ExternalUserId, req.EventKey, req.EventValue, req.ReferenceId, req.Description);
            return Ok(new { CurrentBalance = newBalance });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }

    [HttpPost("redemption/claim")]
    public async Task<IActionResult> ClaimReward([FromBody] RedemptionClaimRequest req, [FromHeader(Name = "x-system-id")] string systemId)
    {
        if (string.IsNullOrEmpty(systemId)) return BadRequest("x-system-id header is required.");

        try
        {
            var success = await _eventService.ClaimRewardAsync(systemId, req.ExternalUserId, req.RewardId);
            return Ok(new { Success = success });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }

    [HttpGet("accounts/{systemId}/{userId}")]
    public async Task<IActionResult> GetAccount(string systemId, string userId)
    {
        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == userId);

        if (account == null) return NotFound();

        return Ok(new LoyaltyAccountResponse
        {
            AccountId = account.Id,
            ExternalUserId = account.ExternalUserId,
            CurrentBalance = account.CurrentBalance ?? 0,
            LifetimePoints = account.LifetimePoints ?? 0,
            Tier = account.Tier ?? string.Empty
        });
    }

    [HttpGet("accounts/{id}/history")]
    public async Task<IActionResult> GetAccountHistory(Guid id)
    {
        var history = await _dbContext.LoyaltyLedgers
            .Where(l => l.AccountId == id)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new 
            {
                l.Id,
                l.PointDelta,
                l.EventKey,
                l.ReferenceId,
                l.Description,
                l.CreatedAt
            })
            .ToListAsync();

        return Ok(history);
    }

    [HttpGet("rewards/{systemId}")]
    public async Task<IActionResult> GetRewards(string systemId)
    {
        var rewards = await _dbContext.LoyaltyRewards
            .Where(r => r.SystemId == systemId && (r.IsActive ?? true))
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Description,
                r.PointCost,
                r.StockQuantity
            })
            .ToListAsync();

        return Ok(rewards);
    }
}
