using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public sealed class CompanyRepository(IUnitOfWork unitOfWork)
    : RepositoryBase(unitOfWork),
        ICompanyRepository
{
    public async Task<IReadOnlyList<Company>> GetAll()
    {
        var sql = """
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            WHERE IsDeleted = 0;
            """;

        var companies = new List<Company>();

        await using var cmd = CreateCommand(sql);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            companies.Add(ConstructCompany(reader));
        }

        return companies;
    }

    public async Task<Company?> GetById(long id)
    {
        var sql = $"""
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            WHERE Id = @id
                AND IsDeleted = 0;
            """;

        await using var cmd = CreateCommand(sql);
        cmd.AddParameter("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return ConstructCompany(reader);
    }

    public async Task<Company?> GetByNameAndIndustry(string name, CompanyIndustry industry)
    {
        var sql = $"""
            SELECT Id, Name, Industry, CreatedAt
            FROM operations_Companies
            WHERE Name = @name
                AND Industry = @industry
                AND IsDeleted = 0;
            """;

        await using var cmd = CreateCommand(sql);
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
        var sql = $"""
            INSERT INTO operations_Companies (Name, Industry, CreatedAt)
            VALUES (@name, @industry, @createdAt);
            SELECT LAST_INSERT_ID();
            """;

        await using var cmd = CreateCommand(sql);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);
        cmd.AddParameter("@createdAt", company.CreatedAt);

        var result = await cmd.ExecuteScalarAsync();

        return Convert.ToInt64(result);
    }

    public async Task<int> Update(Company company)
    {
        var sql = """
            UPDATE operations_Companies
            SET
                Name = @name,
                Industry = @industry
            WHERE Id = @id
                AND IsDeleted = 0;
            """;

        await using var cmd = CreateCommand(sql);
        cmd.AddParameter("@id", company.Id);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);

        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> Delete(long id)
    {
        var sql = """
            UPDATE operations_Companies
            SET IsDeleted = 1
            WHERE Id = @id
                AND IsDeleted = 0;
            """;

        await using var cmd = CreateCommand(sql);
        cmd.AddParameter("@id", id);

        return await cmd.ExecuteNonQueryAsync();
    }

    private static Company ConstructCompany(DbDataReader reader)
    {
        return new Company
        {
            Id = reader.GetInt64("Id"),
            Name = reader.GetString("Name"),
            Industry = (CompanyIndustry)reader.GetInt16("Industry"),
            CreatedAt = reader.GetDateTime("CreatedAt"),
        };
    }
}
