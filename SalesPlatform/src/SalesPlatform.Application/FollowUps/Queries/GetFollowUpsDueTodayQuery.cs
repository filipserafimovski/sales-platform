using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries;

public class GetFollowUpsDueTodayQuery() : IQuery<IReadOnlyList<FollowUpDto>>;
