using EshopAPI.Data;
using EshopAPI.DTOs;
using EshopAPI.Models;
using EshopAPI.Mappings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EshopAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ToListAsync();

            var ordersResponse = orders.Select(order => order.ToResponseDto()).ToList();

            return Ok(ordersResponse);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order is null) return NotFound("Order not found.");

            var orderResponse = order.ToResponseDto();

            return Ok(orderResponse);
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(CreateOrderDto orderDto)
        {
            var order = new Order
            {
                CustomerName = orderDto.CustomerName,
                Email = orderDto.Email,
                ShippingAddress = orderDto.ShippingAddress
            };

            var totalAmount = 0m;

            foreach (var orderItem in orderDto.Items)
            {
                var product = await _context.Products.FindAsync(orderItem.ProductId);
                if (product is null) return NotFound($"Product with ID {orderItem.ProductId} not found.");

                if (orderItem.Quantity > product.Stock)
                {
                    return BadRequest($"Not enough stock for {product.Title}.");
                }

                var orderItemEntity = new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = orderItem.Quantity,
                    UnitPrice = product.Price
                };

                order.OrderItems.Add(orderItemEntity);
                totalAmount += orderItemEntity.Quantity * orderItemEntity.UnitPrice;
                product.Stock -= orderItemEntity.Quantity;
            }

            order.TotalAmount = totalAmount;

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            var orderResponse = order.ToResponseDto();

            return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, orderResponse);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var orderToDelete = await _context.Orders.FindAsync(id);
            if (orderToDelete is null) return NotFound("Order not found.");

            _context.Orders.Remove(orderToDelete);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
