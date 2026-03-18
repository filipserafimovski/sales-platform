using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public sealed class ContactRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IContactRepository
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

        public async Task<ContactDto?> GetById(long id)
        {
            var sql = """
                SELECT
                    con.Id,
                    con.CompanyId,
                    con.Name,
                    con.Email,
                    con.Phone,
                    con.LastContactedOn,
                    com.Name AS CompanyName
                FROM sales_Contacts con
                INNER JOIN operations_Companies com
                    ON con.CompanyId = com.Id
                WHERE con.Id = @id
                    AND con.IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync() ? ConstructContact(reader) : null;
        }

        public async Task<IReadOnlyList<ContactDto>> GetByCompanyId(long companyId)
        {
            var sql = """
                SELECT
                    con.Id,
                    con.CompanyId,
                    con.Name,
                    con.Email,
                    con.Phone,
                    con.LastContactedOn,
                    com.Name AS CompanyName
                FROM sales_Contacts con
                INNER JOIN operations_Companies com
                    ON con.CompanyId = com.Id
                WHERE con.CompanyId = @companyId
                    AND con.IsDeleted = 0
                ORDER BY con.Name;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);

            var list = new List<ContactDto>();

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

        public async Task<ContactDto?> GetByEmail(string email)
        {
            var sql = """
                SELECT
                    con.Id,
                    con.CompanyId,
                    con.Name,
                    con.Email,
                    con.Phone,
                    con.LastContactedOn,
                    com.Name AS CompanyName
                FROM sales_Contacts con
                INNER JOIN operations_Companies com
                    ON con.CompanyId = com.Id
                WHERE con.Email = @email
                    AND con.IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync() ? ConstructContact(reader) : null;
        }

        public async Task<int> UpdateLastContactedOn(long id, DateTime lastContactedOn)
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

        private static ContactDto ConstructContact(DbDataReader reader)
        {
            return new ContactDto(
                reader.GetInt64("Id"),
                reader.GetString("Name"),
                reader.GetString("Email"),
                reader.GetNullableString("Phone"),
                reader.GetInt64("CompanyId"),
                reader.GetString("CompanyName"),
                reader.GetNullableDateTime("LastContactedOn")
            );
        }
    }
}
