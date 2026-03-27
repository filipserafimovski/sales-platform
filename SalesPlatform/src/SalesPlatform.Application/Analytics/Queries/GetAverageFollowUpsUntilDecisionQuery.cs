using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Analytics.Queries;

public class GetAverageFollowUpsUntilDecisionQuery() : IQuery<decimal?>;
