using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class ProductRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IProductRepository
    {
        private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
            string,
            string
        >(StringComparer.OrdinalIgnoreCase)
        {
            ["Name"] = "Name",
            ["Price"] = "Price",
            ["CreatedAt"] = "CreatedAt",
        };

        public async Task<long> Create(Product product, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO operations_Products (Name, Description, Price, CreatedAt)
                VALUES (@name, @description, @price, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@name", product.Name);
            cmd.AddParameter("@description", product.Description);
            cmd.AddParameter("@price", product.Price);
            cmd.AddParameter("@createdAt", product.CreatedAt);

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        public async Task<Product?> GetById(
            long id,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        )
        {
            var sql = """
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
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

            return ConstructProduct(reader);
        }

        public async Task<PagedResult<Product>> GetAll(
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            bool deletedOnly = false,
            string? search = null,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sql = new StringBuilder(
                """
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE IsDeleted = @deletedOnly
                """
            );

            AppendProductSearchPredicate(sql);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "CreatedAt DESC, Id DESC",
                "Id DESC"
            );
            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var list = new List<Product>();
            var totalCount = await CountProducts(deletedOnly, normalizedSearch, cancellationToken);

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructProduct(reader));
            }

            return new PagedResult<Product>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountProducts(
            bool deletedOnly,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Products
                WHERE IsDeleted = @deletedOnly
                """
            );
            AppendProductSearchPredicate(sql);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        private static void AppendProductSearchPredicate(StringBuilder sql)
        {
            sql.AppendLine();
            sql.AppendLine(
                """
                    AND (
                        @search IS NULL
                        OR Name LIKE @search
                        OR COALESCE(Description, '') LIKE @search
                    )
                """
            );
        }

        public async Task<int> Update(Product product, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Products
                SET Name = @name,
                    Description = @description,
                    Price = @price
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", product.Id);
            cmd.AddParameter("@name", product.Name);
            cmd.AddParameter("@description", product.Description);
            cmd.AddParameter("@price", product.Price);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> Restore(long id, CancellationToken cancellationToken)
        {
            var sql = """
                UPDATE operations_Products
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
                FROM operations_Products
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> SoftDelete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Products 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static Product ConstructProduct(DbDataReader reader)
        {
            return new Product
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Description = reader.GetNullableString("Description"),
                Price = reader.GetDecimal("Price"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }
    }
}
