using SalesPlatform.API.Configuration;
using SalesPlatform.Application;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Infrastructure;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;
using SalesPlatform.Infrastructure.Logging;
using SalesPlatform.Infrastructure.Telemetry;

var builder = WebApplication.CreateBuilder(args);
builder.Host.ConfigureSalesPlatformLogging(serviceName: "salesplatform-api");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddInfrastructure().AddApplication();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddJwtAuthentication();
builder.Services.AddSwaggerWithJwt();
var redisConnection = builder.Services.AddHangfireServices();

builder.Services.AddTelemetry(serviceName: "salesplatform-api", redisConnection: redisConnection);

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowFrontend",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod();
        }
    );
});

var app = builder.Build();

app.UseMiddleware<SalesPlatform.API.Middleware.ApiExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHangfireDashboard();

app.UseRouting();
app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapPrometheusScrapingEndpoint("/metrics");

app.Run();
