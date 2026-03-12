using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetCommissionPreviewQuery(long EmployeeId) : IQuery<CommissionPreview>;
