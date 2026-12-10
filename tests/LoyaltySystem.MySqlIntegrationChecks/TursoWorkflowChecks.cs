using System.Data.Common;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

internal static class TursoWorkflowChecks
{
    internal static async Task RunAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "loyalty-isolated-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, "checks.db");
        var probe = new WriteProbe();
        AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseTurso($"Data Source={file.Replace('\\', '/')};Foreign Keys=True").AddInterceptors(probe).Options);
        void Check(bool passed, string message) { if (!passed) throw new InvalidOperationException(message); Console.WriteLine("PASS " + message); }
        try
        {
            var userId = Guid.NewGuid();
            await using (var db = Context())
            {
                await db.Database.EnsureCreatedAsync();
                db.AdminPermissions.Add(new AdminPermission { Name = "rbac.Manage" });
                db.AdminRoles.AddRange(new AdminRole { Name = "Manager" }, new AdminRole { Name = "Staff" });
                db.AdminRolePermissions.Add(new AdminRolePermission { RoleName = "Manager", PermissionName = "rbac.Manage" });
                db.AdminUsers.Add(new AdminUser { Id = userId, Username = "synthetic", PasswordHash = "fixture", Role = "Manager", IsActive = true });
                await db.SaveChangesAsync();
            }
            probe.Commands.Clear();
            await using (var db = Context())
            {
                var result = await new RbacController(new RbacService(db, NullLogger<RbacService>.Instance))
                    .SetPermissions("Manager", new RolePermissionsRequest { Permissions = [] }, default);
                Check(result is ConflictObjectResult, "Turso rejects removal of the last manager");
            }
            Check(probe.Commands.Any(sql => sql.Contains("SET name = name", StringComparison.Ordinal)), "Turso acquires its permission write lock");
            await using (var db = Context())
            {
                Check(await db.AdminRolePermissions.AnyAsync(p => p.RoleName == "Manager" && p.PermissionName == "rbac.Manage"), "Turso rolls back the rejected grant change");
                var result = await new RbacController(new RbacService(db, NullLogger<RbacService>.Instance))
                    .AssignRole(userId, new CreateRoleRequest { Name = "Staff" }, default);
                Check(result is ConflictObjectResult, "Turso rejects reassignment of the last manager");
            }
            await RewardWorkflowChecks.RunAsync(Context, Check, default);
            await FeatureServiceChecks.RunAsync(Context, Check);
        }
        finally
        {
            // Contexts are disposed above; clear only this provider's pooled test connections.
            Turso.Data.Sqlite.SqliteConnection.ClearAllPools();
            var target = Path.GetFullPath(directory);
            var tempRoot = Path.GetFullPath(Path.GetTempPath());
            if (!target.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(target).StartsWith("loyalty-isolated-check-", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected test cleanup path.");
            Directory.Delete(target, recursive: true);
        }
    }

    private sealed class WriteProbe : DbCommandInterceptor
    {
        internal List<string> Commands { get; } = [];
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
