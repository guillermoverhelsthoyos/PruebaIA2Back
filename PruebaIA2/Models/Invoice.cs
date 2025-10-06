namespace PruebaIA2.Models
{
    public class Invoice
    {
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty; // UNIQUE
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public string Status { get; set; } = "NEW";
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
