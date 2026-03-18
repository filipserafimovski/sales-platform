using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Leads.DTOs;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadByIdQuery(long Id) : IQuery<LeadDto>;
}
