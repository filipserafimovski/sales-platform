namespace SalesPlatform.Application.Exceptions;

public class EntityAlreadyBlockedException(string message = "Forbidden") : Exception(message) { }
