using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUp.Queries;

public class GetFollowUpsDueTodayQuery() : IQuery<IReadOnlyList<FollowUpComposite>>;
