namespace SalesPlatform.Application.Abstractions.Auth;

public interface IJwtTokenGenerator
{
    string Generate(Domain.Entities.Employee employee);
}
