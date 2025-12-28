using MySqlConnector;
using SalesPlatform.API.Data.Repositories.Interfaces;
using SalesPlatform.API.Models.Entities;
using SalesPlatform.API.Models.Enums;

namespace SalesPlatform.API.Data.Repositories.Implementations;

public sealed class CompanyRepository(DbConnectionFactory dbConnectionFactory) : ICompanyRepository
{
    private readonly DbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

    public async Task<IReadOnlyList<Company>> GetAllAsync()
    {
        using var connection = _dbConnectionFactory.CreateConnection();
        await connection.OpenAsync();

        var sql = """
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            """;

        var companies = new List<Company>();

        using var cmd = new MySqlCommand(sql, connection);
        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            companies.Add(new Company
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Industry = (CompanyIndustry)reader.GetInt16("Industry"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            });
        }

        return companies;
    }
}
