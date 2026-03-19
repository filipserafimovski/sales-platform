namespace SalesPlatform.Application.Exceptions;

public class ContactAlreadyHandledException(string message = "Forbidden") : Exception(message) { }
