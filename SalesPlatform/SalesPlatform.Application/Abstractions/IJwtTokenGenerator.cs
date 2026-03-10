namespace SalesPlatform.Application.Abstractions;

public interface IJwtTokenGenerator
{
    string Generate(Domain.Entities.Employee employee);
}
