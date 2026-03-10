using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItem.Commands;

public record DeleteOrderItemCommand(long Id) : ICommand;
