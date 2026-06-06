using MotoNexus.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; }

    public int PartId { get; set; }
    public Part Part { get; set; }

    public int Quantity { get; set; }
    public decimal PriceAtPurchase { get; set; } // Store price here in case the part price changes later
    public string? SelectedSize { get; set; }
}