using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LoyaltySystem.Api.Features.Admin;

[ApiController]
[Route("api/v1/admin/rbac")]
[RequirePermission("rbac.Manage")]
public sealed partial class RbacController(
    AppDbContext db,
    ILogger<RbacController> logger) : ControllerBase
{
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
