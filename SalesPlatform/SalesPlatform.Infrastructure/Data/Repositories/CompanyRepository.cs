using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;
using System.Data;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public sealed class CompanyRepository(IDbConnectionFactory dbConnectionFactory) : ICompanyRepository
{
    private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

    public async Task<IReadOnlyList<Company>> GetAllAsync()
    {
        var sql = """
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            """;

        var companies = new List<Company>();

        await using var cmd = await _dbConnectionFactory.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();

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
