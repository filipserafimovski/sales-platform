using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface ILeadRepository
    {
        Task<long> Create(Lead lead, CancellationToken cancellationToken);

        Task<Lead?> GetById(long id, CancellationToken cancellationToken);

        Task<LeadDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<LeadDto>> GetByContactId(
            long contactId,
            CancellationToken cancellationToken
        );

        Task<IReadOnlyList<LeadDto>> GetBySalesRepId(
            long salesRepId,
            CancellationToken cancellationToken
        );

        Task UpdateStatus(long id, LeadStatus status, CancellationToken cancellationToken);

        Task<int> Delete(long id, CancellationToken cancellationToken);

        Task<int> ClearInactiveLeads(CancellationToken cancellationToken);
    }
}
