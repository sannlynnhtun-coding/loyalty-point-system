using LoyaltySystem.Api;
using LoyaltySystem.Configuration;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
builder.AddStageConfig(args);

#region Configure keys and API services

var dataProtectionKeyPath = builder.Configuration["DataProtection:KeyRingPath"] ?? "data-protection-keys";
if (!Path.IsPathRooted(dataProtectionKeyPath))
{
    dataProtectionKeyPath = Path.Combine(builder.Environment.ContentRootPath, dataProtectionKeyPath);
}

Directory.CreateDirectory(dataProtectionKeyPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyPath));

var database = builder.AddLoyaltyApi();

#endregion

var app = builder.Build();

await app.InitializeLoyaltyApi(database);

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapLoyaltyApi();

app.Run();
