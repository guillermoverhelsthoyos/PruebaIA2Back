using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace PruebaIA2.Models
{
    public class OrderLine
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        [JsonIgnore]
        public Order Order { get; set; } = null!;

        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public int Qty { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal TaxRatePct { get; set; }

        public decimal LineTotal { get; set; }
    }
}
