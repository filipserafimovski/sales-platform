using System.Data.Common;

namespace SalesPlatform.Infrastructure.Data
{
    public static class DbCommandExtensions
    {
        public static void AddParameter(this DbCommand cmd, string name, object? value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }

        public static void AddInParameters<T>(
            this DbCommand cmd,
            string paramPrefix,
            IReadOnlyList<T> values,
            out string inClause
        )
        {
            var names = new string[values.Count];

            for (var i = 0; i < values.Count; i++)
            {
                var name = $"@{paramPrefix}{i}";
                cmd.AddParameter(name, values[i]);
                names[i] = name;
            }

            inClause = string.Join(", ", names);
            return;
        }
    }
}
