using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PruebaIA2.Data;
using PruebaIA2.Models;
using PruebaIA2.DTOs;

namespace PruebaIA2.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<InvoicesController> _logger;

    public InvoicesController(AppDbContext context, ILogger<InvoicesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // ✅ POST /invoices — Generar factura desde pedido confirmado
    [HttpPost]
    public async Task<IActionResult> CreateInvoice([FromBody] InvoiceCreateDto dto)
    {
        var order = await _context.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId);

        if (order == null)
            return NotFound("Pedido no encontrado.");

        if (order.Status != "CONFIRMADO")
            return BadRequest("Solo se puede facturar un pedido confirmado.");

        // Cálculos
        var subtotal = order.Lines.Sum(l => l.UnitPrice * l.Qty);
        var tax = order.Lines.Sum(l => (l.UnitPrice * l.Qty) * (l.TaxRatePct / 100));
        var total = subtotal + tax;

        var invoice = new Invoice
        {
            Number = $"INV-{DateTime.UtcNow.Ticks}",
            OrderId = order.Id,
            Status = "PAGADA",
            Subtotal = subtotal,
            Tax = tax,
            Total = total,
            DueDate = dto.DueDate,
            CreatedAt = DateTime.UtcNow
        };

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        return Ok(invoice);
    }

    // ✅ GET /invoices — Listar / buscar
    [HttpGet]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var query = _context.Invoices
            .Include(i => i.Order)
            .ThenInclude(o => o.Customer)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(i =>
                i.Number.Contains(search) ||
                i.Order.Customer.Name.Contains(search));

        if (!string.IsNullOrEmpty(status))
            query = query.Where(i => i.Status == status);

        if (dateFrom.HasValue)
            query = query.Where(i => i.CreatedAt >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(i => i.CreatedAt <= dateTo.Value);

        var total = await query.CountAsync();

        var invoices = await query
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new
            {
                i.Id,
                i.Number,
                i.Status,
                i.Total,
                i.DueDate,
                Customer = i.Order.Customer.Name
            })
            .ToListAsync();

        return Ok(new { total, invoices });
    }

    // ✅ GET /invoices/{id} — Detalle
    [HttpGet("{id}")]
    public async Task<IActionResult> GetInvoiceById(int id)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Order)
            .ThenInclude(o => o.Lines)
            .ThenInclude(l => l.Product)
            .Include(i => i.Order.Customer)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice == null)
            return NotFound();

        return Ok(invoice);
    }

    // ✅ POST /invoices/{id}/cancel — Anular factura
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> CancelInvoice(int id, [FromBody] CancelInvoiceDto dto)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Order)
            .ThenInclude(o => o.Lines)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice == null)
            return NotFound();

        if (invoice.Status == "ANULADA")
            return BadRequest("La factura ya fue anulada.");

        // Marcar como cancelada
        invoice.Status = "ANULADA";

        // ✅ Reversar inventario (similar a cancelación de pedido)
        foreach (var line in invoice.Order.Lines)
        {
            var move = new InventoryMove
            {
                ProductId = line.ProductId,
                RefType = "INVOICE", // compatible con constraint
                RefId = invoice.Id,
                QtyDelta = line.Qty, // regresa stock
                CreatedAt = DateTime.UtcNow
            };
            _context.InventoryMoves.Add(move);

            var product = await _context.Products.FindAsync(line.ProductId);
            if (product != null)
                product.StockQty += line.Qty;
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Factura {Id} anulada. Motivo: {Motivo}", invoice.Id, dto.Motivo);

        return Ok(new { message = "Factura anulada correctamente.", motivo = dto.Motivo });
    }
}
