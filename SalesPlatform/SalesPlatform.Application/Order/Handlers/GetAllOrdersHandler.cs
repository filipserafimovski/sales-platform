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
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderRepository _orderRepo = orderRepo;
        private readonly IEmployeeRepository _employeeRepo = employeeRepo;

        public async Task<IReadOnlyList<Entities.Order>> Handle(GetAllOrdersQuery query)
        {
            return _currentUser.Role switch
            {
                // Admin has access to all
                EmployeeRole.Admin => await _orderRepo.GetAll(),

                // Manager has access to orders created by his managed reps
                EmployeeRole.SalesManager => await _orderRepo.GetBySalesReps(
                    await _employeeRepo.GetManagedSalesRepIds(_currentUser.EmployeeId)
                ),

                // Sales rep has access to orders he created
                EmployeeRole.SalesRep => await _orderRepo.GetBySalesReps([_currentUser.EmployeeId]),

                // Default
                _ => throw new NotImplementedException(),
            };
        }
    }
}