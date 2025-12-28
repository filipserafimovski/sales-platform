using MySqlConnector;

namespace SalesPlatform.API.Data;

public sealed class DbConnectionFactory(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Database connection string is missing.");

    public MySqlConnection CreateConnection()
    {
        return new MySqlConnection(_connectionString);
    }
}
