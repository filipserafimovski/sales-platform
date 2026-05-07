using System.Diagnostics;
using MySqlConnector;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

public sealed class ReviewerToolRunner(ReviewerEnvironmentOptions options)
{
    public Task RunMigrator(string connectionString, CancellationToken cancellationToken)
    {
        return RunTool(
            GetMigratorDllPath(),
            new Dictionary<string, string?>
            {
                ["SALESPLATFORM_MIGRATOR_TARGET_CONNECTION"] = connectionString,
            },
            cancellationToken
        );
    }

    public Task RunSeeder(
        string connectionString,
        ReviewerCredentials credentials,
        CancellationToken cancellationToken
    )
    {
        return RunTool(
            GetSeederDllPath(),
            new Dictionary<string, string?>
            {
                ["SALESPLATFORM_DEFAULT_CONNECTION"] = connectionString,
                ["SALESPLATFORM_SEED_ADMIN_EMAIL"] = credentials.AdminEmail,
                ["SALESPLATFORM_SEED_ADMIN_PASSWORD"] = credentials.AdminPassword,
                ["SALESPLATFORM_SEED_MANAGER_EMAIL"] = credentials.ManagerEmail,
                ["SALESPLATFORM_SEED_MANAGER_PASSWORD"] = credentials.ManagerPassword,
                ["SALESPLATFORM_SEED_SALESREP_EMAIL"] = credentials.SalesRepEmail,
                ["SALESPLATFORM_SEED_SALESREP_PASSWORD"] = credentials.SalesRepPassword,
            },
            cancellationToken
        );
    }

    public string BuildTenantConnectionString(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(options.AdminConnectionString))
        {
            throw new InvalidOperationException(
                "SALESPLATFORM_REVIEWER_ADMIN_CONNECTION is not configured."
            );
        }

        var builder = new MySqlConnectionStringBuilder(options.AdminConnectionString)
        {
            Database = databaseName,
        };

        return builder.ConnectionString;
    }

    private static async Task RunTool(
        string dllPath,
        IReadOnlyDictionary<string, string?> environmentVariables,
        CancellationToken cancellationToken
    )
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        startInfo.ArgumentList.Add(dllPath);

        foreach (var pair in environmentVariables)
        {
            startInfo.Environment[pair.Key] = pair.Value;
        }

        using var process =
            Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Failed to start tool '{dllPath}'.");

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Tool '{Path.GetFileName(dllPath)}' failed with exit code {process.ExitCode}. Output: {output}\nError: {error}"
            );
        }
    }

    private string GetMigratorDllPath()
    {
        return ResolveToolPath(
            "SalesPlatform.Tools.DatabaseMigrator",
            "SalesPlatform.Tools.DatabaseMigrator.dll"
        );
    }

    private string GetSeederDllPath()
    {
        return ResolveToolPath(
            "SalesPlatform.Tools.DataSeeder",
            "SalesPlatform.Tools.DataSeeder.dll"
        );
    }

    private string ResolveToolPath(string toolDirectory, string dllName)
    {
        var candidates = new[]
        {
            Path.Combine(options.ToolsRootPath, toolDirectory, dllName),
            Path.Combine(options.ToolsRootPath, toolDirectory, "bin", "Debug", "net10.0", dllName),
            Path.Combine(
                options.ToolsRootPath,
                toolDirectory,
                "bin",
                "Release",
                "net10.0",
                dllName
            ),
        };

        var path = candidates.FirstOrDefault(File.Exists);
        if (path is null)
        {
            throw new FileNotFoundException($"Could not locate tool '{dllName}'.", candidates[0]);
        }

        return path;
    }
}
