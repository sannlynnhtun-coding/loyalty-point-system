using System.Data;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class RbacController
{
[HttpPut("roles/{role}/permissions")]
    public async Task<IActionResult> SetPermissions(
        string role,
        [FromBody] RolePermissionsRequest request,
        CancellationToken cancellationToken)

{
 return Map(await service.SetPermissions(role, request, cancellationToken));
}
}
