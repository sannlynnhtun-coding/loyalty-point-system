using LoyaltySystem.Api.Features.Shared;
using Microsoft.AspNetCore.Mvc;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Api.Infrastructure;

namespace LoyaltySystem.Api.Features.Accounts;

[ApiController]
[Route("api/v1/accounts")]
public partial class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider _systemProvider;

    public AccountsController(IAccountService accountService, LoyaltySystem.Api.Infrastructure.ICurrentSystemProvider systemProvider)
    {
        _accountService = accountService;
        _systemProvider = systemProvider;
    }

    
    // CRUD + Pagination
}
