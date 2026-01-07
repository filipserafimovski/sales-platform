using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpByIdHandler(ICurrentUser currentUser, IFollowUpRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _repo = repo;

        public async Task<Entities.FollowUp?> Handle(GetFollowUpByIdQuery query)
        {
            var followUp = await _repo.GetById(query.Id) 
                ?? throw new InvalidOperationException($"FollowUp with Id={query.Id} not found.");

            FollowUpGuards.EnsureCanViewOrUpdate(_currentUser, followUp);

            return followUp;
        }
    }
}
