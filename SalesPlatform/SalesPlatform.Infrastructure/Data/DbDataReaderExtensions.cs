using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data;

public static class DbDataReaderExtensions
{
    public static long? GetNullableInt64(this DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);

        if (reader.IsDBNull(ordinal))
        {
            return null;
        }

        return reader.GetInt64(ordinal);
    }
    
    public static DateTime? GetNullableDateTime(this DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);

        if (reader.IsDBNull(ordinal))
        {
            return null;
        }

        return reader.GetDateTime(ordinal);
    }
}