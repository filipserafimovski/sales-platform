using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Queries;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetEmployeeByIdHandler(IEmployeeRepository repo)
    {
        private readonly IEmployeeRepository _repo = repo;

        public Task<Entities.Employee?> Handle(GetEmployeeByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }
}