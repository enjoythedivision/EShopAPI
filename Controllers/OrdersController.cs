using EshopAPI.DTOs;
using EshopAPI.Mappers;
using EshopAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EshopAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly OrderService _orderService;

        public OrdersController(OrderService orderService)
        {
            _orderService = orderService;
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var isAdmin = User.IsInRole("Admin");

            var orders = await _orderService.GetOrdersAsync(userId, isAdmin);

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

            var order = await _orderService.GetOrderByIdAsync(id, userId, isAdmin);

            if (order is null) return NotFound("Order not found.");

            return Ok(order.ToResponseDto());
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(CreateOrderDto orderDto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await _orderService.CreateOrderAsync(orderDto, userId);

            if (result.ProductNotFound)
                return NotFound(result.Error);

            if (result.Error is not null)
                return BadRequest(result.Error);

            var order = result.Order!;

            return CreatedAtAction(
                nameof(GetOrderById),
                new { id = order.Id },
                order.ToResponseDto());
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var deleted = await _orderService.DeleteOrderAsync(id);
            if (!deleted) return NotFound("Order not found.");

            return NoContent();
        }
    }
}
