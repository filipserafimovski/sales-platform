using System.Diagnostics;

namespace SalesPlatform.Infrastructure.Telemetry;

public static class SalesPlatformSources
{
    public static readonly ActivitySource ExternalHttp = new("salesplatform.external-http");

    public static readonly ActivitySource Application = new("salesplatform.application");
}
