using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Products.Commands;

public record UpdateProductPitchCommand(long Id, string? Pitch) : ICommand;
