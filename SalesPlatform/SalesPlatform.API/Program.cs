using SalesPlatform.API.Data;
using SalesPlatform.API.Data.Repositories.Implementations;
using SalesPlatform.API.Data.Repositories.Interfaces;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Singleton services registration
builder.Services.AddSingleton<DbConnectionFactory>();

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
    var dbFactory = scope.ServiceProvider.GetRequiredService<DbConnectionFactory>();

    using var connection = dbFactory.CreateConnection();
    connection.Open();

    using var cmd = new MySqlConnector.MySqlCommand("SELECT 1", connection);
    var result = cmd.ExecuteScalar();

    Console.WriteLine($"Database connectivity test result: {result}");
}

app.Run();
