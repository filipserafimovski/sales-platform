using System.Data.Common;
using MySqlConnector;

namespace SalesPlatform.Infrastructure.Data
{
    public class DbConnectionFactory : IDbConnectionFactory
    {
        private readonly string? _connectionString;

        public DbConnectionFactory(string envVariableName = "SALESPLATFORM_DEFAULT_CONNECTION")
        {
            _connectionString = Environment.GetEnvironmentVariable(envVariableName)?.Trim();
            if (string.IsNullOrWhiteSpace(_connectionString))
            {
                throw new InvalidOperationException(
                    $"Environment variable '{envVariableName}' must be set with a valid DB connection string."
                );
            }
        }

        public async Task<DbConnection> OpenConnectionAsync()
        {
            var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync();
            return conn;
        }
    }
}
