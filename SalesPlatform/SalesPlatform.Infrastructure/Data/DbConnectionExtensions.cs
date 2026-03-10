using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data;

public static class DbConnectionExtensions
{
    public static DbCommand CreateCommand(this DbConnection conn, string sql)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd;
    }
}
