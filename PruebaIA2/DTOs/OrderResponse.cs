// DTOs/OrderResponse.cs
using PruebaIA2.Models;

namespace PruebaIA2.DTOs
{
    public class OrderResponse
    {
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public List<OrderLineResponse> Lines { get; set; } = new();
    }

    public class OrderLineResponse
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TaxRatePct { get; set; }
        public decimal LineTotal { get; set; }
    }
}
