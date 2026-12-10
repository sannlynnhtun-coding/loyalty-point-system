using System.Data.Common;
using LoyaltySystem.Api.Features.Admin;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

if (args.SequenceEqual(["--turso"]))
{
    await TursoWorkflowChecks.RunAsync();
    return;
}

const string Manage = "rbac.Manage";
const string FirstGrant = "accounts.GetAccounts";
const string SecondGrant = "accounts.GetAccountHistory";
var first = Guid.NewGuid();
var second = Guid.NewGuid();
var inactive = Guid.NewGuid();
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
var ct = timeout.Token;
var connection = new MySqlConnector.MySqlConnectionStringBuilder
{
    Server = "127.0.0.1",
    Port = uint.Parse(args.Single()),
    Database = "rbac_test",
    UserID = "root",
    Password = Environment.GetEnvironmentVariable("LOYALTY_RBAC_TEST_PASSWORD")
        ?? throw new InvalidOperationException("Launch this project with Run-MySqlIntegrationChecks.ps1.")
}.ConnectionString;

AppDbContext Context(params IInterceptor[] interceptors) => new(
    new DbContextOptionsBuilder<AppDbContext>()
        .UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 44)))
        .AddInterceptors(interceptors)
        .Options);

RbacController Controller(AppDbContext db) => new(new RbacService(db, NullLogger<RbacService>.Instance));
Task<IActionResult> Set(AppDbContext db, string role, params string[] permissions) =>
    Controller(db).SetPermissions(role, new RolePermissionsRequest { Permissions = permissions }, ct);
Task<IActionResult> Assign(AppDbContext db, Guid user) =>
    Controller(db).AssignRole(user, new CreateRoleRequest { Name = "Staff" }, ct);

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
    Console.WriteLine($"PASS {message}");
}

async Task Seed(bool twoManagers)
{
    await using var db = Context();
    await db.AdminUsers.Where(u => u.Id == first || u.Id == second || u.Id == inactive).ExecuteDeleteAsync(ct);
    await db.AdminRolePermissions.Where(p => p.RoleName == "RoleA" || p.RoleName == "RoleB").ExecuteDeleteAsync(ct);
    await db.AdminRoles.Where(r => r.Name == "RoleA" || r.Name == "RoleB").ExecuteDeleteAsync(ct);
    db.AdminRoles.AddRange(new AdminRole { Name = "RoleA" }, new AdminRole { Name = "RoleB" });
    db.AdminRolePermissions.AddRange(
        new AdminRolePermission { RoleName = "RoleA", PermissionName = Manage },
        new AdminRolePermission { RoleName = "RoleB", PermissionName = Manage });
    db.AdminUsers.AddRange(
        new AdminUser { Id = first, Username = "first", Role = "RoleA", PasswordHash = "fixture", IsActive = true },
        new AdminUser { Id = second, Username = "second", Role = twoManagers ? "RoleB" : "Staff", PasswordHash = "fixture", IsActive = true });
    await db.SaveChangesAsync(ct);
    await db.Database.ExecuteSqlInterpolatedAsync(
        $"INSERT INTO admin_users (id, username, role, password_hash, is_active) VALUES ({inactive}, 'inactive', 'RoleB', 'fixture', 0)", ct);
}

async Task<IActionResult[]> Compete(
    Func<AppDbContext, Task<IActionResult>> action1,
    Func<AppDbContext, Task<IActionResult>> action2)
{
    await using var blocker = Context();
    await using var transaction = await blocker.Database.BeginTransactionAsync(ct);
    await blocker.AdminPermissions.FromSqlRaw(
        "SELECT name FROM admin_permissions WHERE name = 'rbac.Manage' FOR UPDATE").ToListAsync(ct);

    var probe1 = new LockProbe();
    var probe2 = new LockProbe();
    await using var db1 = Context(probe1);
    await using var db2 = Context(probe2);
    var firstCall = action1(db1);
    var secondCall = action2(db2);
    await Task.WhenAll(probe1.Attempted.Task, probe2.Attempted.Task).WaitAsync(ct);
    await Task.Delay(150, ct);
    if (firstCall.IsCompleted || secondCall.IsCompleted)
        throw new InvalidOperationException("Both requests must wait for the held row lock.");
    await transaction.CommitAsync(ct);
    return await Task.WhenAll(firstCall, secondCall).WaitAsync(ct);
}

static bool OneConflict(IActionResult[] results) =>
    results.Count(r => r is NoContentResult) == 1 && results.Count(r => r is ConflictObjectResult) == 1;

await Seed(false);
await using (var write = Context())
await using (var read = Context())
{
    Check(await Set(write, "RoleA", FirstGrant) is ConflictObjectResult,
        "SetPermissions rejects removal of the last active manager; inactive manager does not count");
    var grants = await read.AdminRolePermissions.Where(p => p.RoleName == "RoleA").Select(p => p.PermissionName).ToListAsync(ct);
    Check(grants.SequenceEqual([Manage]), "SetPermissions rolls back both grant deletion and replacement insertion");
}

await using (var write = Context())
await using (var read = Context())
{
    var before = await read.AdminUsers.AsNoTracking().SingleAsync(u => u.Id == first, ct);
    Check(await Assign(write, first) is ConflictObjectResult, "AssignRole rejects reassignment of the last active manager");
    var after = await read.AdminUsers.AsNoTracking().SingleAsync(u => u.Id == first, ct);
    Check(after.Role == before.Role && after.UpdatedAt == before.UpdatedAt, "AssignRole rolls back role and timestamp");
}

await Seed(true);
var replacements = await Compete(db => Set(db, "RoleA", FirstGrant), db => Set(db, "RoleA", SecondGrant));
await using (var read = Context())
{
    var grants = await read.AdminRolePermissions.Where(p => p.RoleName == "RoleA").Select(p => p.PermissionName).ToListAsync(ct);
    Check(replacements.All(r => r is NoContentResult) && grants.Count == 1 && (grants[0] == FirstGrant || grants[0] == SecondGrant),
        "Concurrent SetPermissions requests leave one complete replacement grant set");
}

await Seed(true);
var reassignments = await Compete(db => Assign(db, first), db => Assign(db, second));
await using (var read = Context())
{
    var roles = await read.AdminUsers.Where(u => u.IsActive).Select(u => u.Role).ToListAsync(ct);
    Check(OneConflict(reassignments) && roles.Count(r => r == "Staff") == 1,
        "Concurrent AssignRole requests commit one change and roll back the other");
}

await Seed(true);
var mixed = await Compete(db => Set(db, "RoleA"), db => Assign(db, second));
await using (var read = Context())
{
    var grantRemains = await read.AdminRolePermissions.AnyAsync(p => p.RoleName == "RoleA" && p.PermissionName == Manage, ct);
    var roleRemains = await read.AdminUsers.AnyAsync(u => u.Id == second && u.Role == "RoleB", ct);
    Check(OneConflict(mixed) && grantRemains == (mixed[0] is ConflictObjectResult) && roleRemains == (mixed[1] is ConflictObjectResult),
        "Mixed SetPermissions and AssignRole requests share one lock and preserve exactly one active manager");
}

await RewardWorkflowChecks.RunAsync(() => Context(), Check, ct);
await FeatureServiceChecks.RunAsync(() => Context(), Check);

sealed class LockProbe : DbCommandInterceptor
{
    public TaskCompletionSource Attempted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains("FOR UPDATE", StringComparison.Ordinal))
            Attempted.TrySetResult();
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
