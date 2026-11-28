using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Rewards;

[ApiController]
[Route("api/v1/rewards")]
public partial class RewardsController : ControllerBase
{
    private readonly IRewardService _rewardService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public RewardsController(IRewardService rewardService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _rewardService = rewardService;
        _systemProvider = systemProvider;
    }
}
