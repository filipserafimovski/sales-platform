using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class ProductRepository(IDbConnectionFactory dbConnectionFactory) : IProductRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

        public async Task<long> Create(Product product)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();
            
            var sql = $"""
                INSERT INTO operations_Products (Name, Description, Price, CreatedAt)
                VALUES (@name, @description, @price, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@name", product.Name);
            cmd.AddParameter("@description", product.Description);
            cmd.AddParameter("@price", product.Price);
            cmd.AddParameter("@createdAt", product.CreatedAt);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<Product?> GetById(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, Name, Description, Price, CreatedAt
                FROM operations_Products;
                """;

            var list = new List<Product>();
            await using var cmd = db.CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(ConstructProduct(reader));
            }

            return list;
        }

        public async Task Update(Product product)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                UPDATE operations_Products
                SET Name = @name,
                    Description = @description,
                    Price = @price
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", product.Id);
            cmd.AddParameter("@name", product.Name);
            cmd.AddParameter("@description", product.Description);
            cmd.AddParameter("@price", product.Price);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task Delete(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                DELETE FROM operations_Products 
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        private static Product ConstructProduct(DbDataReader reader)
        {
            return new Product
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Description = reader.IsDBNull("Description") ? null : reader.GetString("Description"),
                Price = reader.GetDecimal("Price"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}