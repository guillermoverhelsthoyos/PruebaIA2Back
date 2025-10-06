using PruebaIA2.Models;

public class InventoryMove
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string RefType { get; set; } = string.Empty;
    public int RefId { get; set; }
    public int QtyDelta { get; set; }
    public DateTime CreatedAt { get; set; }

    public Product Product { get; set; } = null!;
}