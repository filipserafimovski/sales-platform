using SalesPlatform.API.Models.Entities;

namespace SalesPlatform.API.Data.Repositories.Interfaces;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAllAsync();
}
