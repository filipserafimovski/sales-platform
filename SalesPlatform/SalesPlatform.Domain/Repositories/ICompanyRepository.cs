using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAllAsync();
}
