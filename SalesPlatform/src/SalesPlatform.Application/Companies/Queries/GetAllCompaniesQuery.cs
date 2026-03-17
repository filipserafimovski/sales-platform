using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetAllCompaniesQuery() : IQuery<IReadOnlyList<Domain.Entities.Company>>;
}
