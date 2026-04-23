using SalesPlatform.Application.Common;

namespace SalesPlatform.Infrastructure.Configuration;

public sealed class JwtOptions
{
    public required string Key { get; init; }

    public static JwtOptions FromEnvironment()
    {
        var key = EnvironmentSettings.GetString("SALESPLATFORM_JWT_KEY", "");
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Environment variable 'SALESPLATFORM_JWT_KEY' must be set."
            );
        }

        return new JwtOptions { Key = key };
    }
}
