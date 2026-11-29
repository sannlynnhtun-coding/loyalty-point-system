using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoyaltySystem.Configuration;

public static class ConfigurationExtensions
{
    public static WebApplicationBuilder AddStageConfig(this WebApplicationBuilder builder, string[] args)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var configFolderPath = FindConfigFolderPath(builder.Environment.ContentRootPath);
        var baseConfigPath = Path.Combine(configFolderPath, "appsettings.json");

        builder.Configuration.AddJsonFile(baseConfigPath, optional: false, reloadOnChange: true);
        builder.Configuration.AddEnvironmentVariables().AddCommandLine(args);

        var stage = builder.Configuration["Stage"]?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(stage))
        {
            throw new InvalidOperationException("The 'Stage' key is missing in Config/appsettings.json.");
        }

        var stageConfigPath = Path.Combine(configFolderPath, $"custom-setting-{stage}.json");
        builder.Configuration.AddJsonFile(stageConfigPath, optional: false, reloadOnChange: true);

        builder.Configuration.AddEnvironmentVariables().AddCommandLine(args);

        builder.Services.AddOptions();
        builder.Services.Configure<StageSettingsModel>(builder.Configuration);

        return builder;
    }

    private static string FindConfigFolderPath(string contentRootPath)
    {
        var current = new DirectoryInfo(contentRootPath);

        while (current is not null)
        {
            var configPath = Path.Combine(current.FullName, "Config");
            if (Directory.Exists(configPath))
            {
                return configPath;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Unable to locate the Config folder by walking up from the content root path.");
    }
}
