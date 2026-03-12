using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data
{
    public interface IDbConnectionFactory
    {
        Task<DbConnection> OpenConnectionAsync();
    }
}
