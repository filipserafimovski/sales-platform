using MySqlConnector;

namespace SalesPlatform.Tools.DatabaseMigrator;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var targets = DetermineMigrationTargets(args);

        var migrationsPath = Path.Combine(AppContext.BaseDirectory, "Migrations");
        if (!Directory.Exists(migrationsPath))
        {
            Console.WriteLine($"Migrations folder not found at {migrationsPath}");
            return 1;
        }

        foreach (var target in targets)
        {
            await MigrateDatabase(target, migrationsPath);
        }

        return 0;
    }

    private sealed record MigrationTarget(string Name, string ConnectionString);

    private static List<MigrationTarget> DetermineMigrationTargets(string[] args)
    {
        var targets = new List<MigrationTarget>();
        var targetConnection =
            GetConnectionArgument(args)
            ?? Environment.GetEnvironmentVariable("SALESPLATFORM_MIGRATOR_TARGET_CONNECTION");

        if (!string.IsNullOrWhiteSpace(targetConnection))
        {
            var builder = new MySqlConnectionStringBuilder(targetConnection);
            if (string.IsNullOrWhiteSpace(builder.Database))
            {
                throw new Exception(
                    "SALESPLATFORM_MIGRATOR_TARGET_CONNECTION must include a database name."
                );
            }

            targets.Add(new MigrationTarget(builder.Database, builder.ConnectionString));
            return targets;
        }

        var defaultConn = Environment.GetEnvironmentVariable("SALESPLATFORM_DEFAULT_CONNECTION");

        var testConn = Environment.GetEnvironmentVariable("SALESPLATFORM_TEST_DB_CONNECTION");

        if (!string.IsNullOrWhiteSpace(defaultConn))
        {
            targets.Add(BuildTarget(defaultConn));
        }

        if (!string.IsNullOrWhiteSpace(testConn))
        {
            targets.Add(BuildTarget(testConn));
        }

        if (targets.Count == 0)
        {
            throw new InvalidOperationException(
                "Provide --connection, SALESPLATFORM_MIGRATOR_TARGET_CONNECTION, SALESPLATFORM_DEFAULT_CONNECTION, or SALESPLATFORM_TEST_DB_CONNECTION."
            );
        }

        return targets;
    }

    private static string? GetConnectionArgument(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (
                string.Equals(args[i], "--connection", StringComparison.OrdinalIgnoreCase)
                && i + 1 < args.Length
            )
            {
                return args[i + 1];
            }

            const string prefix = "--connection=";
            if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return args[i][prefix.Length..];
            }
        }

        return null;
    }

    private static MigrationTarget BuildTarget(string connectionString)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            throw new InvalidOperationException(
                "Migration connection string must include a database name."
            );
        }

        return new MigrationTarget(builder.Database, builder.ConnectionString);
    }

    private static async Task MigrateDatabase(MigrationTarget target, string migrationsPath)
    {
        var dbName = target.Name;
        Console.WriteLine($"Migrating database: {dbName}");

        if (!await DatabaseExists(target))
        {
            await CreateDatabase(target);
        }

        await using var connection = await OpenConnection(target.ConnectionString);

        await EnsureMigrationTableExists(connection);

        var appliedMigrations = await GetAppliedMigrations(connection);

        foreach (var file in GetMigrationFiles(migrationsPath))
        {
            if (!appliedMigrations.Contains(file.Name))
            {
                await ApplyMigration(connection, dbName, file);
            }
        }

        Console.WriteLine($"Database {dbName} migration complete.\n");
    }

    private static async Task CreateDatabase(MigrationTarget target)
    {
        await using var conn = await OpenConnection(
            GetServerConnectionString(target.ConnectionString)
        );

        var sql = $"""
            CREATE DATABASE IF NOT EXISTS `{target.Name}`;
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static IEnumerable<FileInfo> GetMigrationFiles(string path) =>
        Directory
            .GetFiles(path, "*.sql")
            .Select(f => new FileInfo(f))
            .OrderBy(f => int.Parse(f.Name.Split('_')[0]));

    private static async Task<MySqlConnection> OpenConnection(string connStr)
    {
        const int retries = 10;
        var delay = TimeSpan.FromSeconds(2);

        for (var i = 0; i < retries; i++)
        {
            try
            {
                var conn = new MySqlConnection(connStr);
                await conn.OpenAsync();
                return conn;
            }
            catch
            {
                if (i == retries - 1)
                {
                    throw;
                }
                Console.WriteLine("Waiting for MySQL...");
                await Task.Delay(delay);
            }
        }

        throw new Exception("Could not connect to MySQL");
    }

    private static string GetServerConnectionString(string connectionString)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString) { Database = "" };

        return builder.ConnectionString;
    }

    private static async Task<bool> DatabaseExists(MigrationTarget target)
    {
        await using var conn = await OpenConnection(
            GetServerConnectionString(target.ConnectionString)
        );

        var sql = $"""
            SELECT SCHEMA_NAME 
            FROM INFORMATION_SCHEMA.SCHEMATA
            WHERE SCHEMA_NAME = @name;
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", target.Name);

        return await cmd.ExecuteScalarAsync() != null;
    }

    private static async Task EnsureMigrationTableExists(MySqlConnection conn)
    {
        var sql = """
            CREATE TABLE IF NOT EXISTS schema_Migrations (
                Id BIGINT AUTO_INCREMENT PRIMARY KEY,
                ScriptName VARCHAR(255) NOT NULL UNIQUE,
                AppliedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            """;

        await Execute(conn, sql);
    }

    private static async Task<HashSet<string>> GetAppliedMigrations(MySqlConnection conn)
    {
        var sql = $"""
             SELECT ScriptName
             FROM schema_Migrations;
            """;

        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(reader.GetString("ScriptName"));
        }

        return result;
    }

    private static async Task ApplyMigration(MySqlConnection conn, string dbName, FileInfo file)
    {
        await ApplyMigrationInternal(conn, dbName, file, recordMigration: true);
    }

    private static async Task ApplyMigrationInternal(
        MySqlConnection conn,
        string dbName,
        FileInfo file,
        bool recordMigration
    )
    {
        Console.WriteLine($"Applying {file.Name}...");

        var script = await File.ReadAllTextAsync(file.FullName);
        script = script.Replace("{{DatabaseName}}", dbName);

        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            await using var cmd = new MySqlCommand(script, conn, tx);
            await cmd.ExecuteNonQueryAsync();

            if (recordMigration)
            {
                await RecordMigration(conn, tx, file.Name);
            }

            await tx.CommitAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Migration {file.Name} failed:");
            Console.WriteLine(ex.Message);
            throw;
        }

        Console.WriteLine($"{file.Name} applied.");
    }

    private static async Task RecordMigration(
        MySqlConnection conn,
        MySqlTransaction tx,
        string fileName
    )
    {
        var sql = $"""
            INSERT INTO schema_Migrations (ScriptName)
            VALUES (@name);
            """;

        await using var cmd = new MySqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@name", fileName);

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task Execute(MySqlConnection conn, string sql)
    {
        await using var cmd = new MySqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
