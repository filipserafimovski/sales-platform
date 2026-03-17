using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class ProductRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IProductRepository
    {
        public async Task<long> Create(Product product)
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

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<Product?> GetById(long id)
        {
            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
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

            return ConstructProduct(reader);
        }

        public async Task<IReadOnlyList<Product>> GetAll()
        {
            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE IsDeleted = 0;
                """;

            var list = new List<Product>();
            await using var cmd = CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(ConstructProduct(reader));
            }

            return list;
        }

        public async Task<int> Update(Product product)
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

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> Delete(long id)
        {
            var sql = $"""
                UPDATE operations_Products 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        private static Product ConstructProduct(DbDataReader reader)
        {
            return new Product
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Description = reader.IsDBNull("Description")
                    ? null
                    : reader.GetString("Description"),
                Price = reader.GetDecimal("Price"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }
    }
}
