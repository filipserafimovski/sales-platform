using System.Globalization;

namespace SalesPlatform.Application.Common;

public static class EnvironmentSettings
{
    public static int GetInt(string name, int defaultValue, int minValue = 1)
    {
        var raw = Environment.GetEnvironmentVariable(name);
        if (!int.TryParse(raw, out var value))
        {
            return defaultValue;
        }

        return Math.Max(value, minValue);
    }

    public static string GetString(string name, string defaultValue)
    {
        var raw = Environment.GetEnvironmentVariable(name)?.Trim();
        return string.IsNullOrWhiteSpace(raw) ? defaultValue : raw;
    }

    public static decimal GetDecimal(string name, decimal defaultValue, decimal minValue = 0)
    {
        var raw = Environment.GetEnvironmentVariable(name);
        if (
            !decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
        )
        {
            return defaultValue;
        }

        return Math.Max(value, minValue);
    }

    public static string[] GetCsv(string name, params string[] defaultValues)
    {
        var raw = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValues;
        }

        return raw.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
    }

    public static bool GetBool(string name, bool defaultValue = false)
    {
        var raw = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (bool.TryParse(raw, out var boolValue))
        {
            return boolValue;
        }

        return raw.Trim() switch
        {
            "1" => true,
            "0" => false,
            _ => defaultValue,
        };
    }
}
