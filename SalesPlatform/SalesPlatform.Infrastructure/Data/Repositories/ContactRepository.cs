using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;
using System.Data;
using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public sealed class ContactRepository(IDbConnectionFactory factory) : IContactRepository
    {
        private readonly IDbConnectionFactory _factory = factory;

        public async Task<long> Create(Contact contact)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = """
                    INSERT INTO sales_Contacts
                        (CompanyId, Name, Email, Phone, CreatedBy, LastContactedOn, CreatedAt)
                    VALUES
                        (@companyId, @name, @email, @phone, @createdBy, @lastContactedOn, @createdAt);
                    SELECT LAST_INSERT_ID();
                    """;

            await using var cmd = db.CreateCommand(sql);

            cmd.AddParameter("@companyId", contact.CompanyId);
            cmd.AddParameter("@name", contact.Name);
            cmd.AddParameter("@email", contact.Email);
            cmd.AddParameter("@phone", contact.Phone);
            cmd.AddParameter("@createdBy", contact.CreatedBy);
            cmd.AddParameter("@lastContactedOn", contact.LastContactedOn);
            cmd.AddParameter("@createdAt", contact.CreatedAt);

            var id = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(id);
        }

        public async Task<Contact?> GetById(long id)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = """
                    SELECT
                        Id,
                        CompanyId,
                        Name,
                        Email,
                        Phone,
                        CreatedBy,
                        LastContactedOn,
                        CreatedAt
                    FROM sales_Contacts
                    WHERE Id = @id;
                    """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync()
                ? ConstructContact(reader)
                : null;
        }

        public async Task<IReadOnlyList<Contact>> GetByCompanyId(long companyId)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = """
                    SELECT
                        Id,
                        CompanyId,
                        Name,
                        Email,
                        Phone,
                        CreatedBy,
                        LastContactedOn,
                        CreatedAt
                    FROM sales_Contacts
                    WHERE CompanyId = @companyId;
                    """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);

            var list = new List<Contact>();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructContact(reader));
            }

            return list;
        }

        public async Task Update(Contact contact)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = """
                    UPDATE sales_Contacts
                    SET
                        Name = @name,
                        Email = @email,
                        Phone = @phone,
                        LastContactedOn = @lastContactedOn
                    WHERE Id = @id;
                    """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", contact.Id);
            cmd.AddParameter("@name", contact.Name);
            cmd.AddParameter("@email", contact.Email);
            cmd.AddParameter("@phone", contact.Phone);
            cmd.AddParameter("@lastContactedOn", contact.LastContactedOn);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task Delete(long id)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = $"""
                DELETE FROM sales_Contacts WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<Contact?> GetByEmail(string email)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = """
                    SELECT
                        Id,
                        CompanyId,
                        Name,
                        Email,
                        Phone,
                        CreatedBy,
                        LastContactedOn,
                        CreatedAt
                    FROM sales_Contacts
                    WHERE Email = @email;
                    """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync()
                ? ConstructContact(reader)
                : null;
        }

        private static Contact ConstructContact(DbDataReader reader)
        {
            return new Contact
            {
                Id = reader.GetInt64("Id"),
                CompanyId = reader.GetInt64("CompanyId"),
                Name = reader.GetString("Name"),
                Email = reader.GetString("Email"),
                Phone = reader.IsDBNull("Phone") ? null : reader.GetString("Phone"),
                CreatedBy = reader.GetInt64("CreatedBy"),
                LastContactedOn = reader.IsDBNull("LastContactedOn")
                    ? null
                    : reader.GetDateTime("LastContactedOn"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}
