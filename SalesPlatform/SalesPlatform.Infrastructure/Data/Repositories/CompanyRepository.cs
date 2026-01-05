using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;
using System.Data;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public sealed class CompanyRepository(IDbConnectionFactory dbConnectionFactory) : ICompanyRepository
{
    private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

    public async Task<IReadOnlyList<Company>> GetAll()
    {
        var sql = """
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies;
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

    public async Task<Company?> GetById(long id)
    {
        var sql = $"""
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            WHERE Id = @id;
            """;

        await using var cmd = await _dbConnectionFactory.CreateCommand(sql);
        cmd.AddParameter("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new Company
        {
            Id = reader.GetInt64("Id"),
            Name = reader.GetString("Name"),
            Industry = (CompanyIndustry)reader.GetInt16("Industry"),
            CreatedAt = reader.GetDateTime("CreatedAt")
        };
    }

    public async Task<long> Create(Company company)
    {
        var sql = $"""
            INSERT INTO operations_Companies (Name, Industry, CreatedAt)
            VALUES (@name, @industry, @createdAt);
            SELECT LAST_INSERT_ID();
            """;

        await using var cmd = await _dbConnectionFactory.CreateCommand(sql);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);
        cmd.AddParameter("@createdAt", company.CreatedAt);

        var result = await cmd.ExecuteScalarAsync();

        return Convert.ToInt64(result);
    }

    public async Task Update(Company company)
    {
        var sql = """
        UPDATE operations_Companies
        SET
            Name = @name,
            Industry = @industry
        WHERE Id = @id;
        """;

        await using var cmd = await _dbConnectionFactory.CreateCommand(sql);
        cmd.AddParameter("@id", company.Id);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException(
                $"Company with Id {company.Id} does not exist."
            );
        }
    }

    public async Task Delete(long id)
    {
        var sql = """
            DELETE FROM operations_Companies
            WHERE Id = @id;
            """;

        await using var cmd = await _dbConnectionFactory.CreateCommand(sql);
        cmd.AddParameter("@id", id);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException(
                $"Company with Id {id} does not exist."
            );
        }
    }
}
