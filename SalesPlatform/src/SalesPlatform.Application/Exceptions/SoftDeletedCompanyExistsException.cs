namespace SalesPlatform.Application.Exceptions;

public sealed class SoftDeletedCompanyExistsException : BusinessRuleException
{
    public const string ErrorMessage = "Company already exists but is marked for deletion";

    public SoftDeletedCompanyExistsException()
        : base(ErrorMessage) { }
}
