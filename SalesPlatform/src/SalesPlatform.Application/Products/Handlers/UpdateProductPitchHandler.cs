using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Commands;

namespace SalesPlatform.Application.Products.Handlers;

public sealed class UpdateProductPitchHandler(
    ILogger<UpdateProductPitchHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    ICache cache
) : ICommandHandler<UpdateProductPitchCommand>
{
    public async Task Handle(UpdateProductPitchCommand command, CancellationToken cancellationToken)
    {
        ProductGuards.EnsureCanUpdatePitch(currentUser);

        var product =
            await repository.Products.GetById(command.Id, cancellationToken)
            ?? throw new NotFoundException($"Product with Id = {command.Id} not found");

        product.Description = string.IsNullOrWhiteSpace(command.Pitch)
            ? null
            : command.Pitch.Trim();

        await repository.Products.Update(product, cancellationToken);
        await HandlerHelpers.InvalidateCachedProductsCollection(cache, cancellationToken);

        logger.LogInformation(
            "Employee {EmployeeId} updated pitch for Product {ProductId}",
            currentUser.EmployeeId,
            command.Id
        );
    }
}
