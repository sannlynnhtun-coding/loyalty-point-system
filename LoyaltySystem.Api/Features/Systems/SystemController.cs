using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Systems;

[ApiController]
[Route("api/v1/systems")]
public partial class SystemController : ControllerBase
{
    private readonly ISystemService _systemService;
    private readonly IAdminPrincipalAccessor _principalAccessor;

    public SystemController(ISystemService systemService, IAdminPrincipalAccessor principalAccessor)
    {
        _systemService = systemService;
        _principalAccessor = principalAccessor;
    }
}
