using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Orders.Helpers;

public static class OrderMapper
{
    public static OrderDto ToDto(this Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            LeadId = order.LeadId,
            SalesRepId = order.SalesRepId,
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
        };
    }
}
