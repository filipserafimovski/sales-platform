using SalesPlatform.API.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<DbConnectionFactory>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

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
