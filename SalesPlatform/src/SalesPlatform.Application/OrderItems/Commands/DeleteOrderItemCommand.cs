using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItems.Commands;

public record DeleteOrderItemCommand(long Id) : ICommand;
