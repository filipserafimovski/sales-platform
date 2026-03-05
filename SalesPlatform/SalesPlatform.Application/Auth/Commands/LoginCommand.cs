using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Auth.Commands;

public record LoginCommand(
    string Email,
    string Password
) : ICommand<string>;