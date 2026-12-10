using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class RbacController
{
[HttpPut("users/{id:guid}/role")]
    public async Task<IActionResult> AssignRole(
        Guid id,
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)

{
 return Map(await service.AssignRole(id, request, cancellationToken));
}
}
