using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class ProductRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IProductRepository
    {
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
            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE Id = @id
                    AND IsDeleted = {Convert.ToInt32(deletedOnly)};
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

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
            bool deletedOnly = false
        )
        {
            var countSql = """
                SELECT COUNT(*)
                FROM operations_Products
                WHERE IsDeleted = @deletedOnly;
                """;

            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE IsDeleted = @deletedOnly
                ORDER BY CreatedAt DESC, Id DESC
                LIMIT @limit OFFSET @offset;
                """;

            var list = new List<Product>();
            await using var countCmd = await CreateCommand(countSql, cancellationToken);
            countCmd.AddParameter("@deletedOnly", deletedOnly);
            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));
            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructProduct(reader));
            }

            return new PagedResult<Product>(list, page, pageSize, totalCount);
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
