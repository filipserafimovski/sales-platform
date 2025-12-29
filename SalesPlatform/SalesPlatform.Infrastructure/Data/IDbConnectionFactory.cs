using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data
{
    public interface IDbConnectionFactory
    {
        DbConnection CreateConnection();
        Task<DbCommand> CreateCommand(string sql);
    }
}
