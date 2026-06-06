using MotoNexus.Models;
using System.ComponentModel.DataAnnotations;

namespace MotoNexus.Models
{ 
public class Order
{
    [Key]
    public int Id { get; set; }
    public string? UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.Now;
    public decimal TotalAmount { get; set; }

    // Shipping Details
    [Required] public string FullName { get; set; }
    [Required] public string Address { get; set; }
    [Required] public string City { get; set; }
    [Required] public string PhoneNumber { get; set; }
    public string? OrderNotes { get; set; }

    public string Status { get; set; } = "Pending"; // Pending, Shipped, Delivered, Cancelled

    public List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
}