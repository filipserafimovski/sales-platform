using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpByIdHandler(ICurrentUser currentUser, IFollowUpRepository repo)
        : IQueryHandler<GetFollowUpByIdQuery, Entities.FollowUp>
    {
        public async Task<Entities.FollowUp> Handle(GetFollowUpByIdQuery query)
        {
            var followUp = await repo.GetById(query.Id) 
                ?? throw new NotFoundException($"FollowUp with Id = {query.Id} not found.");

            FollowUpGuards.EnsureCanView(currentUser, followUp);

            return followUp;
        }
    }
}
