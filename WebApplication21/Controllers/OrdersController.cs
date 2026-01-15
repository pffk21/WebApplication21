using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication21.Data;
using WebApplication21.DTOs;
using WebApplication21.Models;

namespace WebApplication21.Controllers;

[ApiController]
[Route("api/[controller]")]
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
            .Include(o => o.User)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .ToListAsync();

        return Ok(orders);
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(OrderCreateDto dto)
    {
        var userExists = await _context.Users.AnyAsync(u => u.Id == dto.UserId);
        if (!userExists) return BadRequest("UserId not found");

        if (dto.Items == null || dto.Items.Count == 0)
            return BadRequest("Order must have at least 1 item");

        var order = new Order
        {
            UserId = dto.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(); 

        foreach (var item in dto.Items)
        {
            if (item.Quantity <= 0) return BadRequest("Quantity must be > 0");

            var productExists = await _context.Products.AnyAsync(p => p.Id == item.ProductId);
            if (!productExists) return BadRequest($"ProductId {item.ProductId} not found");

            _context.OrderItems.Add(new OrderItem
            {
                OrderId = order.Id,
                ProductId = item.ProductId,
                Quantity = item.Quantity
            });
        }

        await _context.SaveChangesAsync();

        return Ok(new { order.Id });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null) return NotFound();
        var items = await _context.OrderItems.Where(x => x.OrderId == id).ToListAsync();
        _context.OrderItems.RemoveRange(items);

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
