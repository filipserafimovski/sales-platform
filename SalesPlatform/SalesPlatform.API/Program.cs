using SalesPlatform.Application;
using SalesPlatform.Infrastructure;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
    .AddInfrastructure()
    .AddApplication();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUser>(sp =>
{
    var httpContext = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!;
    
    var employeeId = long.Parse(httpContext.User.FindFirst("employeeId")?.Value ?? "0");
    var role = Enum.Parse<EmployeeRole>(httpContext.User.FindFirst("role")?.Value ?? "SalesRep");

    // return new CurrentUser(sp.GetRequiredService<IHttpContextAccessor>(), employeeId, role);
    return new CurrentUser(sp.GetRequiredService<IHttpContextAccessor>(), employeeId, EmployeeRole.Admin);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();