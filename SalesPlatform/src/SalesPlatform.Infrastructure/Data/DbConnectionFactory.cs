using System.Data.Common;
using MySqlConnector;

namespace SalesPlatform.Infrastructure.Data
{
    public class DbConnectionFactory : IDbConnectionFactory
    {
        public string ConnectionString { get; }

        public DbConnectionFactory(string envVariableName = "SALESPLATFORM_DEFAULT_CONNECTION")
        {
            ConnectionString =
                Environment.GetEnvironmentVariable(envVariableName)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                throw new InvalidOperationException(
                    $"Environment variable '{envVariableName}' must be set with a valid DB connection string."
                );
            }
        }

        public async Task<DbConnection> OpenConnectionAsync()
        {
            var conn = new MySqlConnection(ConnectionString);
            await conn.OpenAsync();
            return conn;
        }
    }
}
