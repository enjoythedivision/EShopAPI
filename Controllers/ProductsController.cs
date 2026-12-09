using EshopAPI.Data;
using EshopAPI.DTOs;
using EshopAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EshopAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts()
        {
            var products = await _context.Products.ToListAsync();
            return Ok(products);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetProductById(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null) return NotFound("Product not found.");
            return Ok(product);
        }

        [HttpGet("category/{category}")]
        public async Task<IActionResult> GetProductByCategory(Product.Category category)
        {
            var products = await _context.Products
                .Where(p => p.ProductCategory == category)
                .ToListAsync();
            return Ok(products);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateProduct(ProductRequestDto productDto)
        {
            var product = new Product
            {
                Title = productDto.Title,
                Artist = productDto.Artist,
                Description = productDto.Description,
                Price = productDto.Price,
                Stock = productDto.Stock,
                ImageUrl = productDto.ImageUrl,
                ProductCategory = productDto.ProductCategory
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, ProductRequestDto productDto)
        {
            var productToEdit = await _context.Products.FindAsync(id);

            if (productToEdit is null) return NotFound("Product not found.");

            productToEdit.Title = productDto.Title;
            productToEdit.ImageUrl = productDto.ImageUrl;
            productToEdit.Artist = productDto.Artist;
            productToEdit.Description = productDto.Description;
            productToEdit.Price = productDto.Price;
            productToEdit.ProductCategory = productDto.ProductCategory;
            await _context.SaveChangesAsync();
            return Ok(productToEdit);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var productToDelete = await _context.Products.FindAsync(id);

            if (productToDelete is null) return NotFound("Product not found.");

            _context.Products.Remove(productToDelete);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{id}/restock")]
        public async Task<IActionResult> RestockProduct(
            int id, [FromQuery] int quantity)
        {
            if (quantity <= 0)
                return BadRequest("Quantity must be greater than zero.");

            var updatedRows = await _context.Products
                .Where(p => p.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(
                    p => p.Stock,
                    p => p.Stock + quantity));

            if (updatedRows == 0)
                return NotFound("Product not found.");

            return NoContent();
        }
    }
}
