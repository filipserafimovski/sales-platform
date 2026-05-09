using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.FollowUps.Handlers;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Handlers;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Application.Orders.Handlers;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Integration.Tests.Workflows
{
    public abstract class WorkflowTestBase : Helpers.BaseIntegrationTest
    {
        protected long EmployeeId;

        protected Repository Repo = null!;

        [SetUp]
        public async Task SeedData()
        {
            Repo = new Repository(UnitOfWork, Factory);

            EmployeeId = await Repo.Employees.Create(
                new Employee
                {
                    Name = "SalesRep Test",
                    Role = EmployeeRole.SalesRep,
                    Email = "rep@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        protected CreateLeadHandler CreateLeadHandler()
        {
            return new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                Repo,
                new NoOpBackgroundJobScheduler()
            );
        }

        protected MarkFollowUpCompletedHandler CreateMarkFollowUpHandler()
        {
            return new MarkFollowUpCompletedHandler(
                NullLogger<MarkFollowUpCompletedHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                Repo
            );
        }

        protected async Task<long> CreateLead()
        {
            return await CreateLeadHandler()
                .Handle(
                    new CreateLeadCommand(
                        "Contact Test",
                        "contact@test.com",
                        "(555) 123-4567",
                        "Test Company",
                        CompanyIndustry.Tech,
                        DateTime.UtcNow.AddDays(1),
                        "Initial callback"
                    ),
                    CancellationToken.None
                );
        }

        protected async Task<long> CreateOrder(long leadId)
        {
            return await new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                Repo
            ).Handle(new CreateOrderCommand(leadId), CancellationToken.None);
        }

        protected async Task AddOrderItem(long orderId)
        {
            var productId = await Repo.Products.Create(
                new Product
                {
                    Name = $"Workflow product {orderId}",
                    Description = "Workflow test product",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await Repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = orderId,
                    ProductId = productId,
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        protected async Task<int> CountRows(
            string sql,
            params (string Name, object Value)[] parameters
        )
        {
            await using var connection = await Factory.OpenConnectionAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;

            foreach (var (name, value) in parameters)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = name;
                parameter.Value = value;
                command.Parameters.Add(parameter);
            }

            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }
    }
}
