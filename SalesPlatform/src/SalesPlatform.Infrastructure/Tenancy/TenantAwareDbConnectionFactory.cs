using System.Data.Common;
using MySqlConnector;
using SalesPlatform.Infrastructure.Data;

namespace SalesPlatform.Infrastructure.Tenancy;

public sealed class TenantAwareDbConnectionFactory(
    DbConnectionFactory defaultConnectionFactory,
    ITenantContextAccessor tenantContextAccessor
) : IDbConnectionFactory
{
    public async Task<DbConnection> OpenConnectionAsync()
    {
        var connection = new MySqlConnection(
            tenantContextAccessor.Current is null
                ? defaultConnectionFactory.ConnectionString
                : BuildTenantConnectionString(
                    defaultConnectionFactory.ConnectionString,
                    tenantContextAccessor.Current
                )
        );

        await connection.OpenAsync();
        return connection;
    }

    public string GetConnectionString()
    {
        return tenantContextAccessor.Current is null
            ? defaultConnectionFactory.ConnectionString
            : BuildTenantConnectionString(
                defaultConnectionFactory.ConnectionString,
                tenantContextAccessor.Current
            );
    }

    private static string BuildTenantConnectionString(
        string baseConnectionString,
        TenantContext tenantContext
    )
    {
        var builder = new MySqlConnectionStringBuilder(baseConnectionString)
        {
            Database = tenantContext.DatabaseName,
        };

        return builder.ConnectionString;
    }
}
