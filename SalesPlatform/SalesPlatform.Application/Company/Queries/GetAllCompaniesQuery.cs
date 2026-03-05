using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Company.Queries
{
    public record GetAllCompaniesQuery()
        : IQuery<IReadOnlyList<Domain.Entities.Company>>;
}
