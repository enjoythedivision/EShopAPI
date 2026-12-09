using EshopAPI.Data;
using EshopAPI.DTOs;
using EshopAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EshopAPI.Services;

public class OrderService
{
    private readonly AppDbContext _context;

    public OrderService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Order>> GetOrdersAsync(string userId, bool isAdmin)
    {
        return await _context.Orders
            .Where(o => isAdmin || o.UserId == userId)
            .Include(o => o.OrderItems)
            .ToListAsync();
    }

    public async Task<Order?> GetOrderByIdAsync(int id, string userId, bool isAdmin)
    {
        return await _context.Orders
            .Where(o => isAdmin || o.UserId == userId)
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<(Order? Order, string? Error, bool ProductNotFound)> CreateOrderAsync(
        CreateOrderDto orderDto, string? userId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var order = new Order
        {
            CustomerName = orderDto.CustomerName,
            Email = orderDto.Email,
            ShippingAddress = orderDto.ShippingAddress,
            UserId = userId,
        };

        foreach (var orderItem in orderDto.Items)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == orderItem.ProductId);

            if (product is null)
            {
                return (
                    Order: null,
                    Error: $"Product with ID {orderItem.ProductId} not found.",
                    ProductNotFound: true);
            }

            var updatedRows = await _context.Products
                .Where(p => p.Id == orderItem.ProductId &&
                            p.Stock >= orderItem.Quantity)
                .ExecuteUpdateAsync(update => update.SetProperty(
                    p => p.Stock,
                    p => p.Stock - orderItem.Quantity));

            if (updatedRows == 0)
            {
                return (
                    Order: null,
                    Error: $"Not enough stock for {product.Title}.",
                    ProductNotFound: false);
            }

            order.OrderItems.Add(new OrderItem
            {
                ProductTitle = product.Title,
                ProductArtist = product.Artist,
                Quantity = orderItem.Quantity,
                UnitPrice = product.Price
            });
        }

        order.TotalAmount = order.OrderItems.Sum(item => item.Quantity * item.UnitPrice);

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return (Order: order, Error: null, ProductNotFound: false);
    }

    public async Task<bool> DeleteOrderAsync(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order is null) return false;

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();
        return true;
    }
}
