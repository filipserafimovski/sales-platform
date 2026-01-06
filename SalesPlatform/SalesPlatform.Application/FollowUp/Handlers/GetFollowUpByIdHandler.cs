using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpByIdHandler(IFollowUpRepository repo)
    {
        private readonly IFollowUpRepository _repo = repo;

        public Task<Entities.FollowUp?> Handle(GetFollowUpByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }
}
