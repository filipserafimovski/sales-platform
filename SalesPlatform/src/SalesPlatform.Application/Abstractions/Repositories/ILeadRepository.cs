using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface ILeadRepository
    {
        Task<long> Create(Lead lead, CancellationToken cancellationToken);

        Task<Lead?> GetById(long id, CancellationToken cancellationToken, bool deletedOnly = false);

        Task<LeadDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<PagedResult<LeadDto>> GetByContactId(
            long contactId,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        );

        Task<PagedResult<ContactLeadHistoryDto>> GetContactLeadHistory(
            long contactId,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        );

        Task<PagedResult<LeadDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        );

        Task<PagedResult<LeadDto>> GetBySalesRepId(
            long salesRepId,
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken
        );

        Task UpdateStatus(long id, LeadStatus status, CancellationToken cancellationToken);

        Task<int> SoftDelete(long id, CancellationToken cancellationToken);

        Task<int> Restore(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<long>> GetIdsByContactId(
            long contactId,
            CancellationToken cancellationToken,
            bool includeSoftDeleted = false
        );

        Task<int> HardDelete(long id, CancellationToken cancellationToken);

        Task<int> ClearInactiveLeads(CancellationToken cancellationToken);
    }
}
