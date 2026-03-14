using Hangfire;
using SalesPlatform.Application;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Infrastructure;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;
using SalesPlatform.Orchestrator;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureServices(
        (_, services) =>
        {
            services.AddScoped<ICurrentUser, SystemCurrentUser>();

            services.AddInfrastructure();
            services.AddApplication();

            services.AddHangfireServices();
        }
    )
    .Build();

using var scope = builder.Services.CreateScope();
var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
RecurringJobRegistrar.Register(recurringJobs);

builder.Run();
