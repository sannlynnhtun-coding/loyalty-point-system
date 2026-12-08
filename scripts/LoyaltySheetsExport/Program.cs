using System.Globalization;
using System.Text.Json;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

if (args.Length != 2 || args[0] is not ("turso" or "mysql"))
{
    Console.Error.WriteLine("Usage: LoyaltySheetsExport <turso|mysql> <new-private-export-path>");
    return 1;
}

var connection = Environment.GetEnvironmentVariable("LOYALTY_LEGACY_CONNECTION");
if (string.IsNullOrWhiteSpace(connection))
{
    Console.Error.WriteLine("Set LOYALTY_LEGACY_CONNECTION to the source database connection string.");
    return 1;
}

try
{
    var options = new DbContextOptionsBuilder<AppDbContext>();
    if (args[0] == "mysql")
        options.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 13)));
    else
        options.UseTurso(connection);

    await using var db = new AppDbContext(options.Options);
    db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    var sourceSystems = await db.LoyaltySystems.ToListAsync();
    var sourceAccounts = await db.LoyaltyAccounts.ToDictionaryAsync(row => row.Id);
    var sourceRewards = await db.LoyaltyRewards.ToDictionaryAsync(row => row.Id);
    var sourceLedger = await db.LoyaltyLedgers.OrderBy(row => row.Id).ToListAsync();
    var sourceClaims = await db.LoyaltyRedemptions.ToListAsync();
    var sourceAdjustments = await db.RewardStockAdjustments.ToListAsync();
    var sourceMembers = await db.AdminUsers.ToDictionaryAsync(row => row.Id);
    var sourceRoles = await db.AdminRoles.ToListAsync();
    var sourceGrants = await db.AdminRolePermissions.ToListAsync();
    var systemIds = sourceSystems.Select(row => row.SystemId).ToHashSet();
    string SystemFor(string? systemId) => systemId is not null && systemIds.Contains(systemId)
        ? systemId : throw new ExportException("A source record references a missing system.");
    LoyaltyAccount AccountFor(Guid? accountId) => accountId is Guid id && sourceAccounts.TryGetValue(id, out var account)
        ? account : throw new ExportException("A source record references a missing customer.");
    LoyaltyReward RewardFor(Guid? rewardId) => rewardId is Guid id && sourceRewards.TryGetValue(id, out var reward)
        ? reward : throw new ExportException("A source record references a missing reward.");
    var claimDebits = sourceLedger.Where(row => row.EventKey == "REDEEM" && row.PointDelta < 0 &&
            row.AccountId.HasValue && Guid.TryParse(row.ReferenceId, out _))
        .ToLookup(row => (row.AccountId!.Value, Guid.Parse(row.ReferenceId!)));

    var export = new
    {
        Systems = sourceSystems.Select(row => new
        {
            row.SystemId, row.DisplayName,
            ApiKey = row.ApiKey ?? throw new ExportException("A source system lacks an integration key."),
            CreatedAt = Utc(row.CreatedAt), LastApiKeyRotatedAt = OptionalUtc(row.LastApiKeyRotatedAt)
        }).ToArray(),
        Accounts = sourceAccounts.Values.Select(row => new
        {
            row.Id, SystemId = SystemFor(row.SystemId), row.ExternalUserId, row.FullName, row.Mobile, row.Email,
            CurrentBalance = row.CurrentBalance ?? 0, LifetimePoints = row.LifetimePoints ?? 0,
            Tier = row.Tier ?? "Bronze", UpdatedAt = Utc(row.UpdatedAt)
        }).ToArray(),
        Rewards = sourceRewards.Values.Select(row => new
        {
            row.Id, SystemId = SystemFor(row.SystemId), row.Name, Description = row.Description ?? "",
            row.PointCost, StockQuantity = row.StockQuantity ?? 0, IsActive = row.IsActive ?? true
        }).ToArray(),
        Rules = (await db.LoyaltyRules.ToListAsync()).Select(row => new
        {
            row.Id, SystemId = SystemFor(row.SystemId), row.EventKey, row.CalculationType, row.Value,
            Status = row.Status ?? (row.IsActive == true ? "Published" : "Draft"),
            PublishedAt = OptionalUtc(row.PublishedAt)
        }).ToArray(),
        Ledger = sourceLedger.Select(row => new
        {
            Id = row.Id.ToString(CultureInfo.InvariantCulture), SystemId = SystemFor(AccountFor(row.AccountId).SystemId),
            row.AccountId, row.EventKey, row.PointDelta, row.ReferenceId, Description = row.Description ?? "",
            RemainingPoints = row.RemainingPoints ?? 0, CreatedAt = Utc(row.CreatedAt),
            ExpiryDate = OptionalUtc(row.ExpiryDate), row.Metadata
        }).ToArray(),
        Claims = sourceClaims.Select(row =>
        {
            var account = AccountFor(row.AccountId);
            var reward = RewardFor(row.RewardId);
            var system = SystemFor(account.SystemId);
            if (reward.SystemId != system) throw new ExportException("A claim links records in different systems.");
            var debits = claimDebits[(account.Id, row.Id)].ToArray();
            if (debits.Length != 1) throw new ExportException("A claim lacks a unique original point debit.");
            return new
            {
                row.Id, SystemId = system, AccountId = account.Id, RewardId = reward.Id,
                PointCost = -debits[0].PointDelta, ReferenceId = (string?)null, Status = row.Status ?? "Pending",
                row.Notes, row.StaffNote, row.CancelReason, CreatedAt = Utc(row.RedeemedAt),
                HandledAt = OptionalUtc(row.HandledAt), row.HandledBy
            };
        }).ToArray(),
        Stock = sourceAdjustments.Select(row => new
        {
            Id = row.Id.ToString(CultureInfo.InvariantCulture),
            SystemId = SystemFor(RewardFor(row.RewardId).SystemId), row.RewardId, row.QuantityDelta, row.Reason,
            CreatedAt = Utc(row.AdjustedAt), HandledBy = row.AdjustedByAdminUserId is Guid id &&
                sourceMembers.TryGetValue(id, out var member) ? member.Username : "Legacy staff"
        }).ToArray(),
        Members = sourceMembers.Values.Select(row => new
        {
            row.Id, row.Username, PasswordHash = "aspnet:" + row.PasswordHash, row.Role,
            Active = row.IsActive && IsEncodedPassword(row.PasswordHash)
        }).ToArray(),
        Roles = sourceRoles.Select(role => new
        {
            role.Name,
            Permissions = sourceGrants.Where(grant => grant.RoleName == role.Name).Select(grant => grant.PermissionName)
        }).ToArray()
    };

    await using var stream = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.None);
    await JsonSerializer.SerializeAsync(stream, export, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    Console.WriteLine("Exported legacy loyalty data. Keep the export private.");
    return 0;
}
catch (ExportException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Loyalty export failed ({exception.GetType().Name}). Check the source connection, schema, and output path.");
    return 1;
}

static string Utc(DateTime? value) => DateTime.SpecifyKind(value ?? DateTime.UnixEpoch, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);
static string? OptionalUtc(DateTime? value) => value is null ? null : Utc(value);
static bool IsEncodedPassword(string value)
{
    var buffer = new byte[1024];
    return Convert.TryFromBase64String(value, buffer, out var size) &&
        ((buffer[0] == 0 && size == 49) || (buffer[0] == 1 && size >= 45));
}

sealed class ExportException(string message) : Exception(message);
