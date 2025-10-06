using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PruebaIA2.Data;
using PruebaIA2.Models;

namespace PruebaIA2.Controllers
{
    [ApiController]
    [Route("orders")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        // GET /orders?search=&status=&customerId=&page=&pageSize=
        [HttpGet]
        public async Task<IActionResult> GetOrders(
            [FromQuery] string? search,
            [FromQuery] string? status,
            [FromQuery] int? customerId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var query = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Lines)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(o => o.Number.Contains(search));

            if (!string.IsNullOrEmpty(status))
                query = query.Where(o => o.Status == status);

            if (customerId.HasValue)
                query = query.Where(o => o.CustomerId == customerId.Value);

            var total = await query.CountAsync();
            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new { total, data = orders });
        }

        // GET /orders/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            return Ok(order);
        }

        // POST /orders
        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            var customer = await _context.Customers.FindAsync(dto.CustomerId);
            if (customer == null)
                return BadRequest("Invalid customer ID.");

            var order = new Order
            {
                Number = Guid.NewGuid().ToString("N")[..8].ToUpper(),
                CustomerId = dto.CustomerId,
                Status = "NUEVO",
                CreatedAt = DateTime.UtcNow,
                Lines = new List<OrderLine>()
            };

            foreach (var line in dto.Lines)
            {
                var product = await _context.Products.FindAsync(line.ProductId);
                if (product == null)
                    return BadRequest($"Product {line.ProductId} not found.");

                var unitPrice = line.UnitPrice ?? product.Price;
                var taxRate = line.TaxRatePct ?? product.TaxRatePct;
                var lineTotal = (unitPrice * line.Qty) * (1 + taxRate / 100m);

                order.Lines.Add(new OrderLine
                {
                    ProductId = product.Id,
                    Qty = line.Qty, // ahora int
                    UnitPrice = unitPrice,
                    TaxRatePct = taxRate,
                    LineTotal = lineTotal
                });
            }

            order.Subtotal = order.Lines.Sum(l => l.UnitPrice * l.Qty);
            order.Tax = order.Lines.Sum(l => (l.UnitPrice * l.Qty) * (l.TaxRatePct / 100m));
            order.Total = order.Subtotal + order.Tax;

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
        }

        // PUT /orders/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrder(int id, [FromBody] UpdateOrderDto dto)
        {
            var order = await _context.Orders
                .Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            if (order.Status == "CERRADO" || order.Status == "ANULADO")
                return BadRequest("Cannot modify a closed or canceled order.");

            order.CustomerId = dto.CustomerId;
            order.Status = dto.Status;
            order.Lines.Clear();

            foreach (var line in dto.Lines)
            {
                var product = await _context.Products.FindAsync(line.ProductId);
                if (product == null)
                    return BadRequest($"Product {line.ProductId} not found.");

                var unitPrice = line.UnitPrice ?? product.Price;
                var taxRate = line.TaxRatePct ?? product.TaxRatePct;
                var lineTotal = (unitPrice * line.Qty) * (1 + taxRate / 100m);

                order.Lines.Add(new OrderLine
                {
                    ProductId = product.Id,
                    Qty = line.Qty, // int
                    UnitPrice = unitPrice,
                    TaxRatePct = taxRate,
                    LineTotal = lineTotal
                });
            }

            order.Subtotal = order.Lines.Sum(l => l.UnitPrice * l.Qty);
            order.Tax = order.Lines.Sum(l => (l.UnitPrice * l.Qty) * (l.TaxRatePct / 100m));
            order.Total = order.Subtotal + order.Tax;

            await _context.SaveChangesAsync();

            return Ok(order);
        }

        // POST /orders/{id}/confirm
        [HttpPost("{id}/confirm")]
        public async Task<IActionResult> ConfirmOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            if (order.Status != "NUEVO")
                return BadRequest("Only new orders can be confirmed.");

            order.Status = "CONFIRMADO";

            foreach (var line in order.Lines)
            {
                var inv = new InventoryMove
                {
                    ProductId = line.ProductId,
                    RefType = "ORDER",
                    RefId = order.Id,
                    QtyDelta = -line.Qty,
                    CreatedAt = DateTime.UtcNow
                };
                _context.InventoryMoves.Add(inv);
            }

            await _context.SaveChangesAsync();

            return Ok(order);
        }

        // POST /orders/{id}/cancel
        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelOrder(int id, [FromBody] CancelOrderDto? dto)
        {
            var order = await _context.Orders
                .Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            if (order.Status == "ANULADO")
                return BadRequest("Order already canceled.");

            order.Status = "ANULADO";

            // reversar inventario
            foreach (var line in order.Lines)
            {
                var inv = new InventoryMove
                {
                    ProductId = line.ProductId,
                    RefType = "ORDER",
                    RefId = order.Id,
                    QtyDelta = line.Qty,
                    CreatedAt = DateTime.UtcNow
                };
                _context.InventoryMoves.Add(inv);
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Order canceled", reason = dto?.Reason });
        }
    }

    // DTOs
    public class CreateOrderDto
    {
        public int CustomerId { get; set; }
        public List<CreateOrderLineDto> Lines { get; set; } = new();
    }

    public class CreateOrderLineDto
    {
        public int ProductId { get; set; }
        public int Qty { get; set; } // int
        public decimal? UnitPrice { get; set; }
        public decimal? TaxRatePct { get; set; }
    }

    public class UpdateOrderDto : CreateOrderDto
    {
        public string Status { get; set; } = "NUEVO";
    }

    public class CancelOrderDto
    {
        public string? Reason { get; set; }
    }
}
