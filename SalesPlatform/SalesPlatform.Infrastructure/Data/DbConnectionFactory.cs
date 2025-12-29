using MySqlConnector;
using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data
{
    public class DbConnectionFactory : IDbConnectionFactory
    {
        public DbConnection CreateConnection()
        {
            var connectionString = Environment.GetEnvironmentVariable("SALESPLATFORM_DEFAULT_CONNECTION");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Set environment variable SALESPLATFORM_DEFAULT_CONNECTION with your database connection string."
                );
            }

            return new MySqlConnection(connectionString);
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