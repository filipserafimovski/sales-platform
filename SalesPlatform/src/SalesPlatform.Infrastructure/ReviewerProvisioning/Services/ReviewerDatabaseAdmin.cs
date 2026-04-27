using MySqlConnector;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

public sealed class ReviewerDatabaseAdmin(
    ReviewerEnvironmentOptions options,
    DbConnectionFactory connectionFactory
)
{
    public async Task CreateDatabase(string databaseName, CancellationToken cancellationToken)
    {
        await using var connection = await OpenServerConnection(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
            CREATE DATABASE IF NOT EXISTS `{databaseName}`;
            """;

        await cmd.ExecuteNonQueryAsync(cancellationToken);

        await GrantApplicationUserAccess(connection, databaseName, cancellationToken);
    }

    public async Task DropDatabase(string databaseName, CancellationToken cancellationToken)
    {
        await using var connection = await OpenServerConnection(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
            DROP DATABASE IF EXISTS `{databaseName}`;
            """;

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<MySqlConnection> OpenServerConnection(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.AdminConnectionString))
        {
            throw new InvalidOperationException(
                "SALESPLATFORM_REVIEWER_ADMIN_CONNECTION is not configured."
            );
        }

        var builder = new MySqlConnectionStringBuilder(options.AdminConnectionString)
        {
            Database = "",
        };

        var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private async Task GrantApplicationUserAccess(
        MySqlConnection connection,
        string databaseName,
        CancellationToken cancellationToken
    )
    {
        var applicationConnection = new MySqlConnectionStringBuilder(
            connectionFactory.ConnectionString
        );
        if (string.IsNullOrWhiteSpace(applicationConnection.UserID))
        {
            throw new InvalidOperationException(
                "SALESPLATFORM_DEFAULT_CONNECTION must include an application user."
            );
        }

        var hosts = await GetApplicationUserHosts(
            connection,
            applicationConnection.UserID,
            cancellationToken
        );

        if (hosts.Count == 0)
        {
            var password = EscapeSqlLiteral(applicationConnection.Password);
            var user = EscapeSqlLiteral(applicationConnection.UserID);

            await using var createUserCmd = connection.CreateCommand();
            createUserCmd.CommandText = $"""
                CREATE USER IF NOT EXISTS '{user}'@'%' IDENTIFIED BY '{password}';
                """;

            await createUserCmd.ExecuteNonQueryAsync(cancellationToken);
            hosts.Add("%");
        }

        foreach (var host in hosts)
        {
            var escapedUser = EscapeSqlLiteral(applicationConnection.UserID);
            var escapedHost = EscapeSqlLiteral(host);

            await using var grantCmd = connection.CreateCommand();
            grantCmd.CommandText = $"""
                GRANT ALL PRIVILEGES ON `{databaseName}`.* TO '{escapedUser}'@'{escapedHost}';
                """;

            await grantCmd.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<List<string>> GetApplicationUserHosts(
        MySqlConnection connection,
        string userId,
        CancellationToken cancellationToken
    )
    {
        var hosts = new List<string>();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Host
            FROM mysql.user
            WHERE User = @userId;
            """;
        cmd.Parameters.AddWithValue("@userId", userId);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            hosts.Add(reader.GetString("Host"));
        }

        return hosts;
    }

    private static string EscapeSqlLiteral(string value) => value.Replace("'", "''");
}
