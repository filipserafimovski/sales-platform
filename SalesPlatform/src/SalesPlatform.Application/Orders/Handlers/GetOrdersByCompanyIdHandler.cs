using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetOrdersByCompanyIdHandler(
        ILogger<GetOrdersByCompanyIdHandler> logger,
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        ICompanyRepository companyRepo
    ) : IQueryHandler<GetOrdersByCompanyIdQuery, IReadOnlyList<OrderDto>>
    {
        public async Task<IReadOnlyList<OrderDto>> Handle(GetOrdersByCompanyIdQuery query)
        {
            var company = await companyRepo.GetById(query.CompanyId);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.CompanyId} not found");
            }

            OrderGuards.EnsureCanViewByCompany(currentUser);

            logger.LogInformation(
                "All orders for company {CompanyId} fetched by employee {EmployeeId}",
                query.CompanyId,
                currentUser.EmployeeId
            );

            var orders = await orderRepo.GetByCompanyId(query.CompanyId);

            return orders.Select(o => o.ToDto()).ToList();
        }
    }
}
