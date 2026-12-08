using EshopAPI.Data;
using EshopAPI.DTOs;
using EshopAPI.Models;
using EshopAPI.Mappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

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

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            
            var isAdmin = User.IsInRole("Admin");

            var orders = await _context.Orders
                .Where(o => isAdmin || o.UserId == userId)
                .Include(o => o.OrderItems)
                .ToListAsync();

            var ordersResponse = orders.Select(order => order.ToResponseDto()).ToList();

            return Ok(ordersResponse);
        }

        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var isAdmin = User.IsInRole("Admin");

            var order = await _context.Orders
                .Where(o => isAdmin || o.UserId == userId)
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order is null) return NotFound("Order not found.");

            return Ok(order.ToResponseDto());
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(CreateOrderDto orderDto)
        {
            var order = new Order
            {
                CustomerName = orderDto.CustomerName,
                Email = orderDto.Email,
                ShippingAddress = orderDto.ShippingAddress,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            };

            foreach (var orderItem in orderDto.Items)
            {
                var product = await _context.Products.FindAsync(orderItem.ProductId);
                if (product is null) return NotFound($"Product with ID {orderItem.ProductId} not found.");

                if (orderItem.Quantity > product.Stock)
                {
                    return BadRequest($"Not enough stock for {product.Title}.");
                }

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = orderItem.Quantity,
                    UnitPrice = product.Price
                });

                product.Stock -= orderItem.Quantity;
            }

            order.TotalAmount = order.OrderItems.Sum(item => item.Quantity * item.UnitPrice);

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order.ToResponseDto());
        }

        [Authorize(Roles = "Admin")]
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
