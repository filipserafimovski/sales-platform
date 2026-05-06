using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public sealed class CompanyRepository(IUnitOfWork unitOfWork)
    : RepositoryBase(unitOfWork),
        ICompanyRepository
{
    public async Task<PagedResult<Company>> GetAll(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken,
        bool deletedOnly = false
    )
    {
        var normalizedSearch = string.IsNullOrWhiteSpace(search)
            ? null
            : $"%{search.Trim().ToLowerInvariant()}%";

        var searchPredicate = normalizedSearch is null
            ? ""
            : """
                AND (
                    LOWER(Name) LIKE @search
                    OR LOWER(COALESCE(CustomIndustryName, '')) LIKE @search
                )
                """;

        var countSql = $"""
            SELECT COUNT(*)
            FROM operations_Companies
            WHERE IsDeleted = @deletedOnly
                {searchPredicate};
            """;

        var sql = $"""
            SELECT Id, Name, Industry, CustomIndustryName, CreatedAt
            FROM operations_Companies
            WHERE IsDeleted = @deletedOnly
                {searchPredicate}
            ORDER BY Name ASC, Id ASC
            LIMIT @limit OFFSET @offset;
            """;

        var companies = new List<Company>();
        var offset = (page - 1) * pageSize;

        await using var countCmd = await CreateCommand(countSql, cancellationToken);
        countCmd.AddParameter("@deletedOnly", deletedOnly);
        if (normalizedSearch is not null)
        {
            countCmd.AddParameter("@search", normalizedSearch);
        }

        var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@deletedOnly", deletedOnly);
        cmd.AddParameter("@limit", pageSize);
        cmd.AddParameter("@offset", offset);
        if (normalizedSearch is not null)
        {
            cmd.AddParameter("@search", normalizedSearch);
        }

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            companies.Add(ConstructCompany(reader));
        }

        return new PagedResult<Company>(companies, page, pageSize, totalCount);
    }

    public async Task<Company?> GetById(
        long id,
        CancellationToken cancellationToken,
        bool deletedOnly = false
    )
    {
        var sql = $"""
            SELECT Id, Name, Industry, CustomIndustryName, CreatedAt
            FROM operations_Companies
            WHERE Id = @id
                AND IsDeleted = @deletedOnly;
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@id", id);
        cmd.AddParameter("@deletedOnly", deletedOnly);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ConstructCompany(reader);
    }

    public async Task<Company?> GetByNameAndIndustry(
        string name,
        CompanyIndustry industry,
        string? customIndustryName,
        CancellationToken cancellationToken
    )
    {
        var sql = $"""
            SELECT Id, Name, Industry, CustomIndustryName, CreatedAt
            FROM operations_Companies
            WHERE Name = @name
                AND Industry = @industry
                AND CustomIndustryKey = COALESCE(@customIndustryName, '')
                AND IsDeleted = 0;
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@name", name);
        cmd.AddParameter("@industry", (int)industry);
        cmd.AddParameter("@customIndustryName", customIndustryName);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ConstructCompany(reader);
    }

    public async Task<bool> ExistsSoftDeletedByNameAndIndustry(
        string name,
        CompanyIndustry industry,
        string? customIndustryName,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT EXISTS (
                SELECT 1
                FROM operations_Companies
                WHERE Name = @name
                    AND Industry = @industry
                    AND CustomIndustryKey = COALESCE(@customIndustryName, '')
                    AND IsDeleted = 1
            );
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@name", name);
        cmd.AddParameter("@industry", (int)industry);
        cmd.AddParameter("@customIndustryName", customIndustryName);

        return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken)) == 1;
    }

    public async Task<long> Create(Company company, CancellationToken cancellationToken)
    {
        var sql = $"""
            INSERT INTO operations_Companies (Name, Industry, CustomIndustryName, CreatedAt)
            VALUES (@name, @industry, @customIndustryName, @createdAt);
            SELECT LAST_INSERT_ID();
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);
        cmd.AddParameter("@customIndustryName", company.CustomIndustryName);
        cmd.AddParameter("@createdAt", company.CreatedAt);

        var result = await cmd.ExecuteScalarAsync(cancellationToken);

        return Convert.ToInt64(result);
    }

    public async Task<int> Update(Company company, CancellationToken cancellationToken)
    {
        var sql = """
            UPDATE operations_Companies
            SET
                Name = @name,
                Industry = @industry,
                CustomIndustryName = @customIndustryName
            WHERE Id = @id
                AND IsDeleted = 0;
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@id", company.Id);
        cmd.AddParameter("@name", company.Name);
        cmd.AddParameter("@industry", (int)company.Industry);
        cmd.AddParameter("@customIndustryName", company.CustomIndustryName);

        return await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> SoftDelete(long id, CancellationToken cancellationToken)
    {
        var sql = """
            UPDATE operations_Companies
            SET IsDeleted = 1
            WHERE Id = @id
                AND IsDeleted = 0;
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@id", id);

        return await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> Restore(long id, CancellationToken cancellationToken)
    {
        var sql = """
            UPDATE operations_Companies
            SET IsDeleted = 0
            WHERE Id = @id
                AND IsDeleted = 1;
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@id", id);

        return await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> HardDelete(long id, CancellationToken cancellationToken)
    {
        var sql = """
            DELETE
            FROM operations_Companies
            WHERE Id = @id
                AND IsDeleted = 1;
            """;

        await using var cmd = await CreateCommand(sql, cancellationToken);
        cmd.AddParameter("@id", id);

        return await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private static Company ConstructCompany(DbDataReader reader)
    {
        return new Company
        {
            Id = reader.GetInt64("Id"),
            Name = reader.GetString("Name"),
            Industry = (CompanyIndustry)reader.GetInt16("Industry"),
            CustomIndustryName = reader.GetNullableString("CustomIndustryName"),
            CreatedAt = reader.GetDateTime("CreatedAt"),
        };
    }
}
