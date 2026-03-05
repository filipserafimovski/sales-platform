using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Lead.Queries
{
    public record GetLeadByIdQuery(long Id) : IQuery<Domain.Entities.Lead?>;
}
