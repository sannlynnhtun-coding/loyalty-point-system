using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public sealed partial class RbacService
{
    private const string ManagePermission = "rbac.Manage";
    private const string LastManagerConflict = "At least one active user must retain rbac.Manage.";

    private async Task<bool> LockManagePermission(CancellationToken cancellationToken)
    {
        if (!db.Database.IsMySql())
        {
            // Acquire Turso's write lock before checking the last-manager invariant.
            var affected = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE admin_permissions SET name = name WHERE name = {ManagePermission}", cancellationToken);
            return affected == 1;
        }

        #region Lock the existing permission row until the transaction ends

        var permissions = await db.AdminPermissions
            .FromSqlInterpolated($"SELECT name FROM admin_permissions WHERE name = {ManagePermission} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return permissions.Count == 1;

        #endregion
    }

    private Task<bool> HasActivePermissionManager(CancellationToken cancellationToken)
    {
        #region Find an active user whose role grants permission management

        return db.AdminUsers
            .Where(user => user.IsActive)
            .AnyAsync(user => db.AdminRolePermissions.Any(grant =>
                grant.RoleName == user.Role && grant.PermissionName == ManagePermission),
                cancellationToken);

        #endregion
    }
}
