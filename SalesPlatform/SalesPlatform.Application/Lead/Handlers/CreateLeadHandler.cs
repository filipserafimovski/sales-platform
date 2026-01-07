using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class CreateLeadHandler(ICurrentUser currentUser, ILeadRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ILeadRepository _repo = repo;

        public Task<long> Handle(CreateLeadCommand command)
        {
            LeadGuards.EnsureCanCreate(_currentUser);

            var lead = new Entities.Lead
            {
                ContactId = command.ContactId,
                SalesRepId = command.SalesRepId,
                Status = command.Status,
                CreatedAt = DateTime.UtcNow
            };

            return _repo.Create(lead);
        }
    }
}
