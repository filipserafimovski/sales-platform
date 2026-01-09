using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class AddNoCallListEntryHandler(INoCallListRepository repo)
    {
        private readonly INoCallListRepository _repo = repo;

        public async Task<long> Handle(AddNoCallListEntryCommand command)
        {
            if (command.ContactId.HasValue)
            {
                return await _repo.AddContactEntry(
                    command.ContactId.Value, 
                    command.Reason, 
                    command.CreatedBy
                );
            }

            if (command.CompanyId.HasValue)
            {
                return await _repo.AddCompanyEntry(
                    command.CompanyId.Value, 
                    command.Reason, 
                    command.CreatedBy
                );
            }

            throw new InvalidOperationException("Either ContactId or CompanyId must be provided");
        }
    }
}
