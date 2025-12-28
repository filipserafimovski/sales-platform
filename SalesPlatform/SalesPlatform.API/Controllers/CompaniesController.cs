using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Data.Repositories.Interfaces;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("companies")]
public sealed class CompaniesController(ICompanyRepository companyRepository) : ControllerBase
{
    private readonly ICompanyRepository _companyRepository = companyRepository;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var companies = await _companyRepository.GetAllAsync();
        return Ok(companies);
    }
}
