using EshopAPI.DTOs;
using EshopAPI.Models;

namespace EshopAPI.Mappings;

public static class OrderMappings
{
    public static OrderResponseDto ToResponseDto(this Order order) => new()
    {
        Id = order.Id,
        CustomerName = order.CustomerName,
        Email = order.Email,
        ShippingAddress = order.ShippingAddress,
        OrderDate = order.OrderDate,
        TotalAmount = order.TotalAmount,
        Items = order.OrderItems.Select(item => new OrderItemResponseDto
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice
        }).ToList()
    };
}
