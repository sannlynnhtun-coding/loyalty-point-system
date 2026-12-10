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
}
