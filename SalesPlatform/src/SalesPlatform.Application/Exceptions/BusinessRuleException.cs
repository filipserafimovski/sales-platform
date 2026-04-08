namespace SalesPlatform.Application.Exceptions;

public class BusinessRuleException(string message) : InvalidOperationException(message);
