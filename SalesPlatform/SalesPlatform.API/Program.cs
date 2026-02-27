using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;
using SalesPlatform.Domain.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Singleton services registration
builder.Services.AddSingleton<IDbConnectionFactory>(_ => new DbConnectionFactory("SALESPLATFORM_DEFAULT_CONNECTION"));

// Scoped services registration
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();

    await using var db = await dbFactory.OpenConnectionAsync();
    await using var cmd = db.CreateCommand("SELECT 1");
    var result = await cmd.ExecuteScalarAsync();

    Console.WriteLine($"Database connectivity test result: {result}");
}

app.Run();
