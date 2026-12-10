using LoyaltySystem.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminController
{
    [HttpGet("auth/me")]

    public IActionResult Me()
    {
        var actor = GetCurrentActor();
        return Ok(new AdminMeResponse
        {
            UserId = actor.UserId,
            Username = actor.Username,
            Role = actor.Role,
            Permissions = actor.Permissions
        });
    }
}
