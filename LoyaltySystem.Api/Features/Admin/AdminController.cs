using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

[ApiController]
[Route("api/v1/admin")]
public partial class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IAdminAuthService _adminAuthService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;
    private readonly IAdminPrincipalAccessor _principalAccessor;

    public AdminController(
        IAdminService adminService,
        IAdminAuthService adminAuthService,
        LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider,
        IAdminPrincipalAccessor principalAccessor)
    {
        _adminService = adminService;
        _adminAuthService = adminAuthService;
        _systemProvider = systemProvider;
        _principalAccessor = principalAccessor;
    }

    private AdminPrincipalContext GetCurrentActor()
    {
        return _principalAccessor.Current ?? throw new InvalidOperationException("Admin identity is missing.");
    }

    private static bool IsValidRule(string? systemId, string? eventKey, string? calculationType, decimal value)
    {
        if (string.IsNullOrWhiteSpace(systemId) || string.IsNullOrWhiteSpace(eventKey) || value <= 0)
        {
            return false;
        }

        return calculationType is "Ratio" or "Flat";
    }
}
