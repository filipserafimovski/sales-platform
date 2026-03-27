using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.OrderItems.Commands;

public record DeleteOrderItemCommand(long Id) : ICommand;
