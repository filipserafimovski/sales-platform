using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<CompanyDto>> GetAll();

    Task<CompanyDto?> GetById(long id);

    Task<CompanyDto?> GetByNameAndIndustry(string name, CompanyIndustry industry);

    Task<long> Create(Company company);

    Task<int> Update(Company company);

    Task<int> Delete(long id);
}
