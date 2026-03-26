using MySqlConnector;

namespace Tools.DatabaseMigrator;

public static class Program
{
    public static async Task<int> Main()
    {
        var databases = DetermineMigrationTargets();

        var migrationsPath = Path.Combine(AppContext.BaseDirectory, "Migrations");
        if (!Directory.Exists(migrationsPath))
        {
            Console.WriteLine($"Migrations folder not found at {migrationsPath}");
            return 1;
        }

        foreach (var db in databases)
        {
            await MigrateDatabase(db, migrationsPath);
        }

        return 0;
    }

    private static List<string> DetermineMigrationTargets()
    {
        var databases = new List<string>();

        var defaultConn = Environment.GetEnvironmentVariable("SALESPLATFORM_DEFAULT_CONNECTION");

        var testConn = Environment.GetEnvironmentVariable("SALESPLATFORM_TEST_DB_CONNECTION");

        if (!string.IsNullOrWhiteSpace(defaultConn))
        {
            databases.Add("sales_platform");
        }

        if (!string.IsNullOrWhiteSpace(testConn))
        {
            databases.Add("sales_platform_test");
        }

        return databases;
    }

    private static async Task MigrateDatabase(string dbName, string migrationsPath)
    {
        Console.WriteLine($"Migrating database: {dbName}");

        if (!await DatabaseExists(dbName))
        {
            await CreateDatabase(dbName);
        }

        await using var connection = await OpenConnection(GetConnectionString(dbName));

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

    private static async Task CreateDatabase(string dbName)
    {
        await using var conn = await OpenConnection(GetServerConnectionString(dbName));

        var sql = $"""
            CREATE DATABASE IF NOT EXISTS `{dbName}`;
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

    private static string GetConnectionString(string dbName) =>
        dbName switch
        {
            "sales_platform" => Environment.GetEnvironmentVariable(
                "SALESPLATFORM_DEFAULT_CONNECTION"
            ) ?? throw new Exception("SALESPLATFORM_DEFAULT_CONNECTION not set"),

            "sales_platform_test" => Environment.GetEnvironmentVariable(
                "SALESPLATFORM_TEST_DB_CONNECTION"
            ) ?? throw new Exception("SALESPLATFORM_TEST_DB_CONNECTION not set"),

            _ => throw new Exception($"Unknown database {dbName}"),
        };

    private static string GetServerConnectionString(string dbName)
    {
        var connStr = dbName switch
        {
            "sales_platform" => Environment.GetEnvironmentVariable(
                "SALESPLATFORM_DEFAULT_CONNECTION"
            ),
            "sales_platform_test" => Environment.GetEnvironmentVariable(
                "SALESPLATFORM_TEST_DB_CONNECTION"
            ),
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(connStr))
        {
            throw new Exception($"No connection string configured for {dbName}");
        }

        var builder = new MySqlConnectionStringBuilder(connStr) { Database = "" };

        return builder.ConnectionString;
    }

    private static async Task<bool> DatabaseExists(string dbName)
    {
        await using var conn = await OpenConnection(GetServerConnectionString(dbName));

        var sql = $"""
            SELECT SCHEMA_NAME 
            FROM INFORMATION_SCHEMA.SCHEMATA
            WHERE SCHEMA_NAME = @name;
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", dbName);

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
