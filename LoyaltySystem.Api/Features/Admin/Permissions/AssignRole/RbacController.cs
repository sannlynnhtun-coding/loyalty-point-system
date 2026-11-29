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
}
