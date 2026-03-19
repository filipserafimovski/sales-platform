using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Repositories
{
    public interface ILeadRepository
    {
        Task<long> Create(Lead lead);

        Task<Lead?> GetById(long id);

        Task<LeadDto?> GetDtoById(long id);

        Task<IReadOnlyList<LeadDto>> GetByContactId(long contactId);

        Task<IReadOnlyList<LeadDto>> GetBySalesRepId(long salesRepId);

        Task UpdateStatus(long id, LeadStatus status);

        Task<int> Delete(long id);

        Task<int> ClearInactiveLeads();
    }
}
