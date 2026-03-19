using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries;

public record GetFollowUpsDueTodayQuery(DateTime Timestamp) : IQuery<IReadOnlyList<FollowUpDto>>;
