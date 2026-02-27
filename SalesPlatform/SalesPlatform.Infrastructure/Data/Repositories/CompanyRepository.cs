using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;
using System.Data;
using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public sealed class CompanyRepository(IDbConnectionFactory dbConnectionFactory) : ICompanyRepository
{
    private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

    public async Task<IReadOnlyList<Company>> GetAll()
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = """
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies;
            """;

        var companies = new List<Company>();

        await using var cmd = db.CreateCommand(sql);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            companies.Add(ConstructCompany(reader));
        }

        return companies;
    }

    public async Task<Company?> GetById(long id)
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            WHERE Id = @id;
            """;

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return ConstructCompany(reader);
    }

    public async Task<Company?> GetByNameAndIndustry(
        string name,
        CompanyIndustry industry
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            WHERE Name = @name
                AND Industry = @industry;
            """;

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@name", name);
        cmd.AddParameter("@industry", (int)industry);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return ConstructCompany(reader);
    }

    public async Task<long> Create(Company company)
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
            INSERT INTO operations_Companies (Name, Industry, CreatedAt)
            VALUES (@name, @industry, @createdAt);
            SELECT LAST_INSERT_ID();
            """;

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);
        cmd.AddParameter("@createdAt", company.CreatedAt);

        var result = await cmd.ExecuteScalarAsync();

        return Convert.ToInt64(result);
    }

    public async Task Update(Company company)
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = """
            UPDATE operations_Companies
            SET
                Name = @name,
                Industry = @industry
            WHERE Id = @id;
            """;

        await using var cmd = db.CreateCommand(sql);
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
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = """
            DELETE FROM operations_Companies
            WHERE Id = @id;
            """;

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@id", id);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException(
                $"Company with Id {id} does not exist."
            );
        }
    }

    private static Company ConstructCompany(DbDataReader reader)
    {
        return new Company()
        {
            Id = reader.GetInt64("Id"),
            Name = reader.GetString("Name"),
            Industry = (CompanyIndustry)reader.GetInt16("Industry"),
            CreatedAt = reader.GetDateTime("CreatedAt")
        };
    }
}
