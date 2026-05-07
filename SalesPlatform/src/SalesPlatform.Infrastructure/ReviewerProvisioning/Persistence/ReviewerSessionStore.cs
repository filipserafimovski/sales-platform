using System.Data;
using System.Data.Common;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Persistence;

public sealed class ReviewerSessionStore(DbConnectionFactory connectionFactory)
    : IReviewerSessionStore
{
    public async Task Create(ReviewerSession session, CancellationToken cancellationToken)
    {
        var sql = """
            INSERT INTO reviewer_Sessions (
                SessionId,
                DatabaseName,
                RedisNamespace,
                BrowserSessionIdHash,
                Status,
                Stage,
                FailureReason,
                CreatedAtUtc,
                ExpiresAtUtc,
                AdminEmail,
                AdminPassword,
                ManagerEmail,
                ManagerPassword,
                SalesRepEmail,
                SalesRepPassword,
                UpdatedAtUtc
            )
            VALUES (
                @sessionId,
                @databaseName,
                @redisNamespace,
                @browserSessionIdHash,
                @status,
                @stage,
                @failureReason,
                @createdAtUtc,
                @expiresAtUtc,
                @adminEmail,
                @adminPassword,
                @managerEmail,
                @managerPassword,
                @salesRepEmail,
                @salesRepPassword,
                @updatedAtUtc
            );
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync();
        await using var cmd = connection.CreateCommand(sql);
        AddSessionParameters(cmd, session);

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task HardDelete(string sessionId, CancellationToken cancellationToken)
    {
        var sql = """
            DELETE FROM reviewer_Sessions
            WHERE SessionId = @sessionId;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync();
        await using var cmd = connection.CreateCommand(sql);
        cmd.AddParameter("@sessionId", sessionId);

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task EnsureSchema(CancellationToken cancellationToken)
    {
        var sql = """
            CREATE TABLE IF NOT EXISTS reviewer_Sessions (
                SessionId CHAR(32) PRIMARY KEY,
                DatabaseName VARCHAR(64) NOT NULL UNIQUE,
                RedisNamespace VARCHAR(128) NOT NULL UNIQUE,
                BrowserSessionIdHash CHAR(64) NOT NULL,
                Status VARCHAR(32) NOT NULL,
                Stage VARCHAR(64) NOT NULL,
                FailureReason TEXT NULL,
                CreatedAtUtc DATETIME NOT NULL,
                ExpiresAtUtc DATETIME NOT NULL,
                AdminEmail VARCHAR(255) NOT NULL,
                AdminPassword VARCHAR(255) NOT NULL,
                ManagerEmail VARCHAR(255) NOT NULL,
                ManagerPassword VARCHAR(255) NOT NULL,
                SalesRepEmail VARCHAR(255) NOT NULL,
                SalesRepPassword VARCHAR(255) NOT NULL,
                UpdatedAtUtc DATETIME NOT NULL,
                INDEX IX_reviewer_Sessions_BrowserSessionIdHash (BrowserSessionIdHash),
                INDEX IX_reviewer_Sessions_ExpiresAtUtc (ExpiresAtUtc)
            );
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync();
        await using var cmd = connection.CreateCommand(sql);

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<ReviewerSession?> GetActiveByBrowserSessionIdHash(
        string browserSessionIdHash,
        DateTime utcNow,
        CancellationToken cancellationToken
    )
    {
        const string sql = """
            SELECT *
            FROM reviewer_Sessions
            WHERE BrowserSessionIdHash = @browserSessionIdHash
              AND ExpiresAtUtc > @utcNow
              AND Status IN ('provisioning', 'ready')
            ORDER BY CreatedAtUtc DESC
            LIMIT 1;
            """;

        return await QuerySingleAsync(
            sql,
            cmd =>
            {
                cmd.AddParameter("@browserSessionIdHash", browserSessionIdHash);
                cmd.AddParameter("@utcNow", utcNow);
            },
            cancellationToken
        );
    }

    public async Task<ReviewerSession?> GetBySessionId(
        string sessionId,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT *
            FROM reviewer_Sessions
            WHERE SessionId = @sessionId
            LIMIT 1;
            """;

        return await QuerySingleAsync(
            sql,
            cmd => cmd.AddParameter("@sessionId", sessionId),
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<ReviewerSession>> GetExpiredSessions(
        DateTime utcNow,
        int limit,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT *
            FROM reviewer_Sessions
            WHERE ExpiresAtUtc <= @utcNow
            ORDER BY ExpiresAtUtc
            LIMIT @limit;
            """;

        var sessions = new List<ReviewerSession>();

        await using var connection = await connectionFactory.OpenConnectionAsync();
        await using var cmd = connection.CreateCommand(sql);
        cmd.AddParameter("@utcNow", utcNow);
        cmd.AddParameter("@limit", limit);

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            sessions.Add(ConstructReviewerSession(reader));
        }

        return sessions;
    }

    public async Task UpdateState(
        string sessionId,
        string status,
        string stage,
        string? failureReason,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            UPDATE reviewer_Sessions
            SET Status = @status,
                Stage = @stage,
                FailureReason = @failureReason,
                UpdatedAtUtc = @updatedAtUtc
            WHERE SessionId = @sessionId;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync();
        await using var cmd = connection.CreateCommand(sql);
        cmd.AddParameter("@sessionId", sessionId);
        cmd.AddParameter("@status", status);
        cmd.AddParameter("@stage", stage);
        cmd.AddParameter("@failureReason", failureReason);
        cmd.AddParameter("@updatedAtUtc", DateTime.UtcNow);

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<ReviewerSession?> QuerySingleAsync(
        string sql,
        Action<DbCommand> configure,
        CancellationToken cancellationToken
    )
    {
        await using var connection = await connectionFactory.OpenConnectionAsync();
        await using var cmd = connection.CreateCommand(sql);
        configure(cmd);

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ConstructReviewerSession(reader);
    }

    private static void AddSessionParameters(DbCommand cmd, ReviewerSession session)
    {
        cmd.AddParameter("@sessionId", session.SessionId);
        cmd.AddParameter("@databaseName", session.DatabaseName);
        cmd.AddParameter("@redisNamespace", session.RedisNamespace);
        cmd.AddParameter("@browserSessionIdHash", session.BrowserSessionIdHash);
        cmd.AddParameter("@status", session.Status);
        cmd.AddParameter("@stage", session.Stage);
        cmd.AddParameter("@failureReason", session.FailureReason);
        cmd.AddParameter("@createdAtUtc", session.CreatedAtUtc);
        cmd.AddParameter("@expiresAtUtc", session.ExpiresAtUtc);
        cmd.AddParameter("@adminEmail", session.Credentials.AdminEmail);
        cmd.AddParameter("@adminPassword", session.Credentials.AdminPassword);
        cmd.AddParameter("@managerEmail", session.Credentials.ManagerEmail);
        cmd.AddParameter("@managerPassword", session.Credentials.ManagerPassword);
        cmd.AddParameter("@salesRepEmail", session.Credentials.SalesRepEmail);
        cmd.AddParameter("@salesRepPassword", session.Credentials.SalesRepPassword);
        cmd.AddParameter("@updatedAtUtc", DateTime.UtcNow);
    }

    private static ReviewerSession ConstructReviewerSession(DbDataReader reader)
    {
        var sessionIdOrdinal = reader.GetOrdinal("SessionId");
        var databaseNameOrdinal = reader.GetOrdinal("DatabaseName");
        var redisNamespaceOrdinal = reader.GetOrdinal("RedisNamespace");
        var browserSessionIdHashOrdinal = reader.GetOrdinal("BrowserSessionIdHash");
        var statusOrdinal = reader.GetOrdinal("Status");
        var stageOrdinal = reader.GetOrdinal("Stage");
        var createdAtUtcOrdinal = reader.GetOrdinal("CreatedAtUtc");
        var expiresAtUtcOrdinal = reader.GetOrdinal("ExpiresAtUtc");
        var adminEmailOrdinal = reader.GetOrdinal("AdminEmail");
        var adminPasswordOrdinal = reader.GetOrdinal("AdminPassword");
        var managerEmailOrdinal = reader.GetOrdinal("ManagerEmail");
        var managerPasswordOrdinal = reader.GetOrdinal("ManagerPassword");
        var salesRepEmailOrdinal = reader.GetOrdinal("SalesRepEmail");
        var salesRepPasswordOrdinal = reader.GetOrdinal("SalesRepPassword");

        return new ReviewerSession(
            reader.GetString(sessionIdOrdinal),
            reader.GetString(databaseNameOrdinal),
            reader.GetString(redisNamespaceOrdinal),
            reader.GetString(browserSessionIdHashOrdinal),
            reader.GetString(statusOrdinal),
            reader.GetString(stageOrdinal),
            reader.GetDateTime(createdAtUtcOrdinal),
            reader.GetDateTime(expiresAtUtcOrdinal),
            new ReviewerCredentials(
                reader.GetString(adminEmailOrdinal),
                reader.GetString(adminPasswordOrdinal),
                reader.GetString(managerEmailOrdinal),
                reader.GetString(managerPasswordOrdinal),
                reader.GetString(salesRepEmailOrdinal),
                reader.GetString(salesRepPasswordOrdinal)
            ),
            reader.GetNullableString("FailureReason")
        );
    }
}
