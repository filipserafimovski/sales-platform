using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public sealed class CompanyRepository(IUnitOfWork unitOfWork)
    : RepositoryBase(unitOfWork),
        ICompanyRepository
{
    private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
        string,
        string
    >(StringComparer.OrdinalIgnoreCase)
    {
        ["Name"] = "Name",
        ["CreatedAt"] = "CreatedAt",
    };

    public async Task<PagedResult<Company>> GetAll(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken,
        bool deletedOnly = false,
        string? sortBy = null,
        SortDirection sortDirection = SortDirection.Desc
    )
    {
        var normalizedSearch = string.IsNullOrWhiteSpace(search)
            ? null
            : $"%{search.Trim().ToLowerInvariant()}%";

        var sql = new StringBuilder(
            """
            SELECT Id, Name, Industry, CustomIndustryName, CreatedAt
            FROM operations_Companies
            WHERE IsDeleted = @deletedOnly
            """
        );

        AppendCompanySearchPredicate(sql);

        var orderBy = SqlSortBuilder.Build(
            sortBy,
            sortDirection,
            SortColumns,
            "Name ASC, Id ASC",
            "Id ASC"
        );
        sql.AppendLine($"ORDER BY {orderBy}");

        sql.AppendLine("LIMIT @limit OFFSET @offset;");

        var companies = new List<Company>();
        var offset = (page - 1) * pageSize;
        var totalCount = await CountCompanies(deletedOnly, normalizedSearch, cancellationToken);

        await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
        cmd.AddParameter("@deletedOnly", deletedOnly);
        cmd.AddParameter("@search", normalizedSearch);
        cmd.AddParameter("@limit", pageSize);
        cmd.AddParameter("@offset", offset);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            companies.Add(ConstructCompany(reader));
        }

        return new PagedResult<Company>(companies, page, pageSize, totalCount);
    }

    private async Task<int> CountCompanies(
        bool deletedOnly,
        string? normalizedSearch,
        CancellationToken cancellationToken
    )
    {
        var sql = new StringBuilder(
            """
            SELECT COUNT(*)
            FROM operations_Companies
            WHERE IsDeleted = @deletedOnly
            """
        );
        AppendCompanySearchPredicate(sql);
        sql.AppendLine(";");

        await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
        cmd.AddParameter("@deletedOnly", deletedOnly);
        cmd.AddParameter("@search", normalizedSearch);

        return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
    }

    private static void AppendCompanySearchPredicate(StringBuilder sql)
    {
        sql.AppendLine();
        sql.AppendLine(
            """
                AND (
                    @search IS NULL
                    OR LOWER(Name) LIKE @search
                    OR LOWER(COALESCE(CustomIndustryName, '')) LIKE @search
                )
            """
        );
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
