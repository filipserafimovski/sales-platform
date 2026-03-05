using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetAllOrdersHandler(
        ICurrentUser currentUser, 
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetAllOrdersQuery, IReadOnlyList<Entities.Order>>
    {
        public async Task<IReadOnlyList<Entities.Order>> Handle(GetAllOrdersQuery _)
        {
            return currentUser.Role switch
            {
                // Admin has access to all
                EmployeeRole.Admin => await orderRepo.GetAll(),

                // Manager has access to orders created by his managed reps
                EmployeeRole.SalesManager => await orderRepo.GetBySalesReps(
                    await employeeRepo.GetManagedSalesRepIds(currentUser.EmployeeId)
                ),

                // Sales rep has access to orders he created
                EmployeeRole.SalesRep => await orderRepo.GetBySalesReps([currentUser.EmployeeId]),

                // Default
                _ => throw new NotImplementedException(),
            };
        }
    }
}