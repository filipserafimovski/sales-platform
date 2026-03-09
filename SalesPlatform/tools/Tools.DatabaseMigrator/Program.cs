using MySqlConnector;

namespace Tools.DatabaseMigrator;

public static class Program
{
    public static async Task<int> Main()
    {
        var testDbConnection = Environment.GetEnvironmentVariable("SALESPLATFORM_TEST_DB_CONNECTION");

        var databases = new List<string> { "sales_platform" };
        if (!string.IsNullOrWhiteSpace(testDbConnection))
        {
            databases.Add("sales_platform_test");
        }

        var migrationsPath = Path.Combine(FindGitRoot(), "database", "migrations");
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

    private static async Task MigrateDatabase(string dbName, string migrationsPath)
    {
        Console.WriteLine($"Migrating database: {dbName}");

        if (!await DatabaseExists(dbName))
        {
            await RunFirstMigration(dbName, migrationsPath);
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

    private static IEnumerable<FileInfo> GetMigrationFiles(string path) =>
        Directory
            .GetFiles(path, "*.sql")
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.Name, StringComparer.Ordinal);

    private static async Task RunFirstMigration(string dbName, string migrationsPath)
    {
        await using var serverConn = await OpenConnection(GetServerConnectionString());

        var firstMigration = GetMigrationFiles(migrationsPath).FirstOrDefault();
        if (firstMigration == null)
        {
            return;
        }

        await ApplyMigrationInternal(serverConn, dbName, firstMigration, recordMigration: false);

        await using var dbConn = await OpenConnection(GetConnectionString(dbName));

        await EnsureMigrationTableExists(dbConn);

        await using var tx = await dbConn.BeginTransactionAsync();
        await RecordMigration(dbConn, tx, firstMigration.Name);
        await tx.CommitAsync();

        Console.WriteLine($"{firstMigration.Name} recorded in schema_Migrations.");
    }

    private static async Task<MySqlConnection> OpenConnection(string connStr)
    {
        var conn = new MySqlConnection(connStr);
        await conn.OpenAsync();
        return conn;
    }

    private static string GetConnectionString(string dbName) =>
        dbName switch
        {
            "sales_platform" =>
                Environment.GetEnvironmentVariable("SALESPLATFORM_DEFAULT_CONNECTION")
                ?? throw new Exception("SALESPLATFORM_DEFAULT_CONNECTION not set"),

            "sales_platform_test" =>
                Environment.GetEnvironmentVariable("SALESPLATFORM_TEST_DB_CONNECTION")
                ?? throw new Exception("SALESPLATFORM_TEST_DB_CONNECTION not set"),

            _ => throw new Exception($"Unknown database {dbName}")
        };

    private static string GetServerConnectionString()
    {
        var connStr =
            Environment.GetEnvironmentVariable("SALESPLATFORM_DEFAULT_CONNECTION")
            ?? throw new Exception("SALESPLATFORM_DEFAULT_CONNECTION not set");

        var builder = new MySqlConnectionStringBuilder(connStr)
        {
            Database = ""
        };

        return builder.ConnectionString;
    }

    private static async Task<bool> DatabaseExists(string dbName)
    {
        await using var conn = await OpenConnection(GetServerConnectionString());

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

    private static async Task ApplyMigration(
        MySqlConnection conn,
        string dbName,
        FileInfo file
    )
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

    private static string FindGitRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);

        while (
            dir != null && 
            !Directory.Exists(Path.Combine(dir.FullName, ".git"))
        )
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new Exception("Git root not found.");
    }
}