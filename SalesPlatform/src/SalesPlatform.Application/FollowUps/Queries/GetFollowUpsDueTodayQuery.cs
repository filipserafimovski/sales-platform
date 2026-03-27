using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries;

public record GetFollowUpsDueTodayQuery(DateTime Timestamp) : IQuery<IReadOnlyList<FollowUpDto>>;
