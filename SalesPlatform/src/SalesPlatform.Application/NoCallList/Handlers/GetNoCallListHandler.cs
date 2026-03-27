using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class GetNoCallListHandler(
    ILogger<CheckContactNoCallHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetNoCallListQuery, IReadOnlyList<NoCallListEntryDto>>
{
    public async Task<IReadOnlyList<NoCallListEntryDto>> Handle(
        GetNoCallListQuery _,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Employee {EmployeeId} just retrieved the No-Call-List",
            currentUser.EmployeeId
        );

        return await repository.NoCallList.GetAll(cancellationToken);
    }
}
