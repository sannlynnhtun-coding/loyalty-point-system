using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LoyaltySystem.Api.Features.Admin;

[ApiController]
[Route("api/v1/admin/rbac")]
[RequirePermission("rbac.Manage")]
public sealed partial class RbacController(
    IRbacService service) : ControllerBase
{

private IActionResult Map(RbacOutcome result) => result.Status switch { 200 => Ok(result.Body), 204 => NoContent(), 400 => BadRequest(result.Body), 404 => NotFound(result.Body), 409 => Conflict(result.Body), _ => StatusCode(result.Status, result.Body) };
}
public sealed class CreateRoleRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public string Name { get; set; } = "";
}
public sealed class RolePermissionsRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public string[] Permissions { get; set; } = [];
}
