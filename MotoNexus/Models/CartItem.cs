using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; // Add this

namespace MotoNexus.Models
{
    public class CartItem
    {
        [Key]
        public int Id { get; set; }

        public string UserId { get; set; }

        // Change ProductId to PartId to be consistent with your other models
        public int PartId { get; set; }

        // Add this Navigation Property
        [ForeignKey("PartId")]
        public virtual Part Part { get; set; }

        public string ProductName { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string SelectedSize { get; set; }

        public decimal Total => Price * Quantity;
    }
}