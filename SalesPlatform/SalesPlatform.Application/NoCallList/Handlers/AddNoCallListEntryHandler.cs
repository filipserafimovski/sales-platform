using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class AddNoCallListEntryHandler(
        ICurrentUser currentUser,
        INoCallListRepository repo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly INoCallListRepository _repo = repo;

        public async Task<long> Handle(AddNoCallListEntryCommand command)
        {
            NoCallListEntryValidator.Validate(
                command.ContactId,
                command.CompanyId,
                command.Reason
            );

            if (command.ContactId.HasValue)
            {
                return await _repo.AddContactEntry(
                    command.ContactId.Value, 
                    command.Reason, 
                    _currentUser.EmployeeId
                );
            }

            if (command.CompanyId.HasValue)
            {
                return await _repo.AddCompanyEntry(
                    command.CompanyId.Value, 
                    command.Reason,
                    _currentUser.EmployeeId
                );
            }

            throw new InvalidOperationException("Either ContactId or CompanyId must be provided");
        }
    }
}
