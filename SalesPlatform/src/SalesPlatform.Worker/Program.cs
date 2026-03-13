using Hangfire;
using SalesPlatform.Application;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Infrastructure;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureServices(
        (_, services) =>
        {
            services.AddScoped<ICurrentUser, SystemCurrentUser>();

            services.AddInfrastructure();
            services.AddApplication();

            services.AddHangfireServices();
            services.AddHangfireServer();
        }
    )
    .Build();

builder.Run();
