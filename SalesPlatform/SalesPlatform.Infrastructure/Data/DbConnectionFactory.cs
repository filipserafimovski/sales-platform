using MySqlConnector;
using System.Data.Common;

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

        public DbConnection CreateConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        public async Task<DbCommand> CreateCommand(string sql)
        {
            var conn = CreateConnection();
            await conn.OpenAsync();
            var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return cmd;
        }
    }
}