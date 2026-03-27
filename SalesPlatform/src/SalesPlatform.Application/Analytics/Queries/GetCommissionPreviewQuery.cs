using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetCommissionPreviewQuery(long EmployeeId) : IQuery<CommissionPreview>;
