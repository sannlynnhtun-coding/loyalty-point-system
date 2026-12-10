using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpPost("auth/login")]
    public async Task<IActionResult> Login([FromBody] AdminLoginRequest request)
    {
        var session = await _adminAuthService.LoginAsync(request);
        if (session == null)
        {
            return Unauthorized("Invalid username or password.");
        }

        return Ok(session);
    }
}
