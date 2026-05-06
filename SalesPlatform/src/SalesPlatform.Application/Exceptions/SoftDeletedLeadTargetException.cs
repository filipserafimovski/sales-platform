namespace SalesPlatform.Application.Exceptions;

public sealed class SoftDeletedLeadTargetException : BusinessRuleException
{
    public const string ErrorMessage =
        "Contact or company already exists but is marked for deletion";

    public SoftDeletedLeadTargetException()
        : base(ErrorMessage) { }
}
