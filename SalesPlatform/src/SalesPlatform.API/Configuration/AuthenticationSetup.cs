using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SalesPlatform.Infrastructure.Configuration;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.API.Configuration;

public static class AuthenticationSetup
{
    public static void AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtOptions, ITenantContextAccessor>(
                (options, jwtOptions, tenantContextAccessor) =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtOptions.Key)
                        ),
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = context =>
                        {
                            var tenantSessionClaim = context
                                .Principal?.FindFirst(TenantConstants.SessionClaimType)
                                ?.Value;
                            var currentTenantSessionId = tenantContextAccessor.Current?.SessionId;

                            if (string.IsNullOrWhiteSpace(currentTenantSessionId))
                            {
                                if (!string.IsNullOrWhiteSpace(tenantSessionClaim))
                                {
                                    context.Fail(
                                        "Tenant-scoped token cannot be used without an active tenant session."
                                    );
                                }

                                return Task.CompletedTask;
                            }

                            if (
                                !string.Equals(
                                    tenantSessionClaim,
                                    currentTenantSessionId,
                                    StringComparison.Ordinal
                                )
                            )
                            {
                                context.Fail("Token does not belong to the active tenant session.");
                            }

                            return Task.CompletedTask;
                        },
                    };
                }
            );

        services.AddAuthorization();
    }
}
