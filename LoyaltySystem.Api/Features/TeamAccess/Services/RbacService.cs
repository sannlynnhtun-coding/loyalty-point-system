using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
namespace LoyaltySystem.Api.Features.Admin;
public readonly record struct RbacOutcome(int Status, object? Body = null);
public interface IRbacService
{
Task<RbacOutcome> AssignRole(
        Guid id,
        CreateRoleRequest request,
        CancellationToken cancellationToken)
;
Task<RbacOutcome> CreateRole(CreateRoleRequest request)
;
Task<RbacOutcome> Get() ;
Task<RbacOutcome> SetPermissions(
        string role,
        RolePermissionsRequest request,
        CancellationToken cancellationToken)
;
}
public sealed partial class RbacService(AppDbContext db, ILogger<RbacService> logger) : IRbacService
{

public async Task<RbacOutcome> AssignRole(
        Guid id,
        CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        #region Serialize role changes and look up the target role and user

        await using var transaction = await db.Database.BeginTransactionAsync(
            db.Database.IsMySql() ? IsolationLevel.ReadCommitted : IsolationLevel.Serializable,
            cancellationToken);

        var permissionLocked = await LockManagePermission(cancellationToken);

        if (!permissionLocked)
        {
            logger.LogWarning("AssignRole: Permission catalog entry is missing. User ID: {UserId}", id);

            return Conflict(LastManagerConflict);
        }

        var role = await db.AdminRoles.FirstOrDefaultAsync(r => r.Name == request.Name, cancellationToken);

        if (role is null)
            return BadRequest("Unknown role.");

        var user = await db.AdminUsers.FindAsync([id], cancellationToken);

        if (user is null)
            return NotFound("User not found.");

        #endregion

        #region Save the assignment and verify permission management remains available

        user.Role = role.Name;
        user.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        var hasActiveManager = await HasActivePermissionManager(cancellationToken);

        if (!hasActiveManager)
        {
            logger.LogInformation("AssignRole: Rolling back because no active permission manager would remain. User ID: {UserId}", id);

            return Conflict(LastManagerConflict);
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("AssignRole: Assigned role {Role} to user {UserId}.", role.Name, id);

        return NoContent();

        #endregion
    }


public async Task<RbacOutcome> CreateRole(CreateRoleRequest request)
    {
        var name = request.Name.Trim();
        if (name.Length == 0 || name.Length > 20) return BadRequest("Role name must contain 1 to 20 characters.");
        if (await db.AdminRoles.AnyAsync(r => r.Name == name)) return Conflict("Role already exists.");
        db.AdminRoles.Add(new AdminRole { Name = name });
        await db.SaveChangesAsync();
        return Ok(new { Name = name });
    }


public async Task<RbacOutcome> Get() => Ok(new {
        Roles = await db.AdminRoles.AsNoTracking().ToListAsync(),
        Permissions = await db.AdminPermissions.AsNoTracking().ToListAsync(),
        Grants = await db.AdminRolePermissions.AsNoTracking().ToListAsync(),
        Users = await db.AdminUsers.Select(u => new { u.Id, u.Username, u.Role, u.IsActive }).ToListAsync()
    });


public async Task<RbacOutcome> SetPermissions(
        string role,
        RolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        #region Serialize permission changes and validate the request

        await using var transaction = await db.Database.BeginTransactionAsync(
            db.Database.IsMySql() ? IsolationLevel.ReadCommitted : IsolationLevel.Serializable,
            cancellationToken);

        var permissionLocked = await LockManagePermission(cancellationToken);

        if (!permissionLocked)
        {
            logger.LogWarning("SetPermissions: Permission catalog entry is missing. Role: {Role}", role);

            return Conflict(LastManagerConflict);
        }

        var roleExists = await db.AdminRoles.AnyAsync(r => r.Name == role, cancellationToken);

        if (!roleExists)
            return NotFound("Role not found.");

        var names = request.Permissions.Distinct(StringComparer.Ordinal).ToArray();
        var valid = await db.AdminPermissions
            .Where(p => names.Contains(p.Name))
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        if (names.Except(valid, StringComparer.Ordinal).Any())
            return BadRequest("Unknown permission.");

        #endregion

        #region Replace the role grants and verify permission management remains available

        var existing = await db.AdminRolePermissions
            .Where(p => p.RoleName == role)
            .ToListAsync(cancellationToken);

        db.AdminRolePermissions.RemoveRange(existing.Where(p => !names.Contains(p.PermissionName)));
        db.AdminRolePermissions.AddRange(names
            .Except(existing.Select(p => p.PermissionName))
            .Select(permission => new AdminRolePermission
            {
                RoleName = role,
                PermissionName = permission
            }));

        await db.SaveChangesAsync(cancellationToken);

        var hasActiveManager = await HasActivePermissionManager(cancellationToken);

        if (!hasActiveManager)
        {
            logger.LogInformation("SetPermissions: Rolling back because no active permission manager would remain. Role: {Role}", role);

            return Conflict(LastManagerConflict);
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("SetPermissions: Updated role {Role} with {PermissionCount} grants.", role, names.Length);

        return NoContent();

        #endregion
    }

    private static RbacOutcome Ok(object value) => new(200, value);
    private static RbacOutcome BadRequest(object value) => new(400, value);
    private static RbacOutcome Conflict(object value) => new(409, value);
    private static RbacOutcome NotFound(object value) => new(404, value);
    private static RbacOutcome NoContent() => new(204);
}
