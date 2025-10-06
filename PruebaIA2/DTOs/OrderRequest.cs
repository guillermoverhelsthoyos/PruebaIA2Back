namespace PruebaIA2.DTOs
{
    public class OrderCreateRequest
    {
        public int CustomerId { get; set; }

        public List<OrderLineRequest> Lines { get; set; } = new();
    }

    public class OrderLineRequest
    {
        public int ProductId { get; set; }
        public int Qty { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? TaxRatePct { get; set; }
    }
}
