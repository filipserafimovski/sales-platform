using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Handlers;
using SalesPlatform.Application.Company.Handlers;
using SalesPlatform.Application.Product.Handlers;
using SalesPlatform.Application.Contact.Handlers;
using SalesPlatform.Application.Employee.Handlers;
using SalesPlatform.Application.FollowUp.Handlers;
using SalesPlatform.Application.NoCallList.Handlers;
using SalesPlatform.Application.Order.Handlers;
using SalesPlatform.Application.OrderItem.Handlers;
using SalesPlatform.Infrastructure.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Singleton services registration
builder.Services.AddSingleton<IDbConnectionFactory>(_ => new DbConnectionFactory("SALESPLATFORM_DEFAULT_CONNECTION"));

// Scoped services registration
// --- UnitOfWork: scoped per handler/operation
builder.Services.AddScoped<IUnitOfWork>(sp =>
{
    var factory = sp.GetRequiredService<IDbConnectionFactory>();
    // Note: CreateAsync opens the connection immediately
    return UnitOfWork.CreateAsync(factory).GetAwaiter().GetResult();
});

// ---------------------------
// Repositories (scoped, use scoped UoW)
// ---------------------------
builder.Services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<IContactRepository, ContactRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IFollowUpRepository, FollowUpRepository>();
builder.Services.AddScoped<ILeadRepository, LeadRepository>();
builder.Services.AddScoped<INoCallListRepository, NoCallListRepository>();
builder.Services.AddScoped<IOrderItemRepository, OrderItemRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// ---------------------------
// Handlers - Analytics
// ---------------------------
builder.Services.AddScoped<GetHighestGrossingProductsHandler>();
builder.Services.AddScoped<GetRevenueBySalesRepHandler>();
builder.Services.AddScoped<GetRevenueBySalesManagerHandler>();
builder.Services.AddScoped<GetRevenueByCompanyHandler>();
builder.Services.AddScoped<GetRevenueByIndustryHandler>();
builder.Services.AddScoped<GetDailyLoggedLeadsHandler>();
builder.Services.AddScoped<GetMonthlyLoggedLeadsHandler>();
builder.Services.AddScoped<GetAverageFollowUpsUntilDecisionHandler>();

// ---------------------------
// Handlers - Companies
// ---------------------------
builder.Services.AddScoped<CreateCompanyHandler>();
builder.Services.AddScoped<UpdateCompanyHandler>();
builder.Services.AddScoped<GetCompanyByIdHandler>();
builder.Services.AddScoped<GetAllCompaniesHandler>();
builder.Services.AddScoped<DeleteCompanyHandler>();

// ---------------------------
// Handlers - Contacts
// ---------------------------
builder.Services.AddScoped<CreateContactHandler>();
builder.Services.AddScoped<UpdateContactHandler>();
builder.Services.AddScoped<GetContactByIdHandler>();
builder.Services.AddScoped<GetContactsByCompanyIdHandler>();
builder.Services.AddScoped<DeleteContactHandler>();

// ---------------------------
// Handlers - Employees
// ---------------------------
builder.Services.AddScoped<CreateEmployeeHandler>();
builder.Services.AddScoped<GetEmployeeByIdHandler>();
builder.Services.AddScoped<GetAllEmployeesHandler>();
builder.Services.AddScoped<DeleteEmployeeHandler>();

// ---------------------------
// Handlers - FollowUps
// ---------------------------
builder.Services.AddScoped<CreateFollowUpHandler>();
builder.Services.AddScoped<UpdateFollowUpHandler>();
builder.Services.AddScoped<MarkFollowUpCompletedHandler>();
builder.Services.AddScoped<DeleteFollowUpHandler>();
builder.Services.AddScoped<GetFollowUpByIdHandler>();
builder.Services.AddScoped<GetFollowUpsByLeadIdHandler>();
builder.Services.AddScoped<GetPendingFollowUpsByEmployeeIdHandler>();

// ---------------------------
// Handlers - Leads
// ---------------------------
builder.Services.AddScoped<CreateLeadHandler>();
builder.Services.AddScoped<UpdateLeadStatusHandler>();
builder.Services.AddScoped<DeleteLeadHandler>();
builder.Services.AddScoped<GetLeadByIdHandler>();
builder.Services.AddScoped<GetLeadsByContactIdHandler>();
builder.Services.AddScoped<GetLeadsBySalesRepIdHandler>();

// ---------------------------
// Handlers - NoCallList
// ---------------------------
builder.Services.AddScoped<AddNoCallListEntryHandler>();
builder.Services.AddScoped<RemoveNoCallListEntryHandler>();
builder.Services.AddScoped<CheckContactNoCallHandler>();
builder.Services.AddScoped<CheckCompanyNoCallHandler>();

// ---------------------------
// Handlers - OrderItems
// ---------------------------
builder.Services.AddScoped<CreateOrderItemHandler>();
builder.Services.AddScoped<GetOrderItemsByOrderIdHandler>();
builder.Services.AddScoped<DeleteOrderItemsByOrderIdHandler>();

// ---------------------------
// Handlers - Orders
// ---------------------------
builder.Services.AddScoped<CreateOrderHandler>();
builder.Services.AddScoped<GetOrderByIdHandler>();
builder.Services.AddScoped<GetAllOrdersHandler>();
builder.Services.AddScoped<GetOrdersByCompanyIdHandler>();
builder.Services.AddScoped<DeleteOrderHandler>();

// ---------------------------
// Handlers - Products
// ---------------------------
builder.Services.AddScoped<CreateProductHandler>();
builder.Services.AddScoped<UpdateProductHandler>();
builder.Services.AddScoped<DeleteProductHandler>();
builder.Services.AddScoped<GetProductByIdHandler>();
builder.Services.AddScoped<GetAllProductsHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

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
