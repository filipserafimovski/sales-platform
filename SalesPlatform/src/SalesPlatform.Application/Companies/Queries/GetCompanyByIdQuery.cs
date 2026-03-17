using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetCompanyByIdQuery(long Id) : IQuery<Domain.Entities.Company>;
}
