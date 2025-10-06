using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PruebaIA2.Data;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace PruebaIA2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        // 📊 Ventas por fecha
        // GET /api/reports/sales?dateFrom=2025-10-01&dateTo=2025-10-06
        [HttpGet("sales")]
        public async Task<IActionResult> GetSalesReport([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
        {
            var query = _context.Invoices
                .Include(i => i.Order)
                .ThenInclude(o => o.Customer)
                .AsQueryable();

            if (dateFrom.HasValue)
                query = query.Where(i => i.CreatedAt >= dateFrom.Value);

            if (dateTo.HasValue)
                query = query.Where(i => i.CreatedAt <= dateTo.Value);

            var data = await query
                .Where(i => i.Status == "PAGADA" || i.Status == "ABIERTA")
                .Select(i => new
                {
                    i.Id,
                    i.Number,
                    Customer = i.Order.Customer.Name,
                    i.CreatedAt,
                    i.Subtotal,
                    i.Tax,
                    i.Total,
                    i.Status
                })
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            var summary = new
            {
                TotalFacturas = data.Count,
                VentasTotales = data.Sum(d => d.Total),
                ImpuestoTotal = data.Sum(d => d.Tax),
                SubtotalTotal = data.Sum(d => d.Subtotal)
            };

            return Ok(new { summary, data });
        }

        // 💰 Cartera abierta (facturas pendientes)
        // GET /api/reports/receivables?customerId=1&asOf=2025-10-06
        [HttpGet("receivables")]
        public async Task<IActionResult> GetReceivablesReport([FromQuery] int? customerId, [FromQuery] DateTime? asOf)
        {
            var query = _context.Invoices
                .Include(i => i.Order)
                .ThenInclude(o => o.Customer)
                .AsQueryable();

            query = query.Where(i => i.Status == "ABIERTA");

            if (customerId.HasValue)
                query = query.Where(i => i.Order.CustomerId == customerId.Value);

            if (asOf.HasValue)
                query = query.Where(i => i.DueDate <= asOf.Value);

            var data = await query
                .Select(i => new
                {
                    i.Id,
                    i.Number,
                    Customer = i.Order.Customer.Name,
                    i.DueDate,
                    i.Total,
                    DiasVencido = EF.Functions.DateDiffDay(i.DueDate, DateTime.UtcNow)
                })
                .OrderBy(i => i.DueDate)
                .ToListAsync();

            var totalCartera = data.Sum(d => d.Total);

            return Ok(new
            {
                TotalFacturas = data.Count,
                TotalCartera = totalCartera,
                data
            });
        }
    }
}
