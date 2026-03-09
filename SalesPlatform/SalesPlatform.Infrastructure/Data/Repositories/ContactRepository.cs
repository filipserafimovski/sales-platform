using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;
using System.Data;
using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public sealed class ContactRepository(IUnitOfWork unitOfWork) : RepositoryBase(unitOfWork), IContactRepository
    {
        public async Task<long> Create(Contact contact)
        {
            var sql = """
                    INSERT INTO sales_Contacts
                        (CompanyId, Name, Email, Phone, CreatedBy, LastContactedOn, CreatedAt)
                    VALUES
                        (@companyId, @name, @email, @phone, @createdBy, @lastContactedOn, @createdAt);
                    SELECT LAST_INSERT_ID();
                    """;

            await using var cmd = CreateCommand(sql);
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
                    WHERE Id = @id
                        AND IsDeleted = 0;
                    """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync()
                ? ConstructContact(reader)
                : null;
        }

        public async Task<IReadOnlyList<Contact>> GetByCompanyId(long companyId)
        {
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
                    WHERE CompanyId = @companyId
                        AND IsDeleted = 0;
                    """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);

            var list = new List<Contact>();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructContact(reader));
            }

            return list;
        }

        public async Task<int> Update(Contact contact)
        {
            var sql = """
                    UPDATE sales_Contacts
                    SET
                        Name = @name,
                        Email = @email,
                        Phone = @phone,
                        LastContactedOn = @lastContactedOn
                    WHERE Id = @id
                        AND IsDeleted = 0;
                    """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", contact.Id);
            cmd.AddParameter("@name", contact.Name);
            cmd.AddParameter("@email", contact.Email);
            cmd.AddParameter("@phone", contact.Phone);
            cmd.AddParameter("@lastContactedOn", contact.LastContactedOn);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> Delete(long id)
        {
            var sql = $"""
                UPDATE sales_Contacts 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<Contact?> GetByEmail(string email)
        {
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
                    WHERE Email = @email
                        AND IsDeleted = 0;
                    """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync()
                ? ConstructContact(reader)
                : null;
        }

        public async Task<int> UpdateLastContactedOn(
            long id,
            DateTime lastContactedOn
        )
        {
            var sql = $"""
                       UPDATE  sales_Contacts
                       SET LastContactedOn = @lastContactedOn
                       WHERE Id = @id
                        AND IsDeleted = 0;
                       """;
            
            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@lastContactedOn", lastContactedOn);
            cmd.AddParameter("@id", id);
            
            return await cmd.ExecuteNonQueryAsync();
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
