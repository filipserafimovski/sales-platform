using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;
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

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@name", product.Name);
            cmd.AddParameter("@description", product.Description);
            cmd.AddParameter("@price", product.Price);
            cmd.AddParameter("@createdAt", product.CreatedAt);

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        public async Task<Product?> GetById(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructProduct(reader);
        }

        public async Task<IReadOnlyList<Product>> GetAll(CancellationToken cancellationToken)
        {
            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE IsDeleted = 0;
                """;

            var list = new List<Product>();
            await using var cmd = CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructProduct(reader));
            }

            return list;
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

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", product.Id);
            cmd.AddParameter("@name", product.Name);
            cmd.AddParameter("@description", product.Description);
            cmd.AddParameter("@price", product.Price);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> Delete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Products 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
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
