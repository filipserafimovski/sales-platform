using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Analytics.Commands;

public sealed record CleanupActivityReportsCommand : ICommand;
