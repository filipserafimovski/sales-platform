using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Queries;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetAllEmployeesHandler(IEmployeeRepository repo)
    {
        private readonly IEmployeeRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Employee>> Handle(GetAllEmployeesQuery query)
        {
            return _repo.GetAll();
        }
    }
}