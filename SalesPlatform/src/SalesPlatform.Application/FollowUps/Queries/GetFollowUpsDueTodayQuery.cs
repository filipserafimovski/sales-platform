using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUps.Queries;

public class GetFollowUpsDueTodayQuery() : IQuery<IReadOnlyList<FollowUpComposite>>;
