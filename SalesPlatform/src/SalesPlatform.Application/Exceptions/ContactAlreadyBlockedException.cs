namespace SalesPlatform.Application.Exceptions;

public class ContactAlreadyBlockedException(string message = "Forbidden") : Exception(message) { }
