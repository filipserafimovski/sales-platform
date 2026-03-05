using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Company.Queries
{
    public record GetCompanyByIdQuery(long Id)
        : IQuery<Domain.Entities.Company?>;
}
