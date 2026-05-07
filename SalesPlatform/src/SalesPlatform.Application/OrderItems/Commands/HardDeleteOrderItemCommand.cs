using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.OrderItems.Commands;

public record HardDeleteOrderItemCommand(long Id) : ICommand;
