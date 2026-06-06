using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MotoNexus.Models
{
    public class Part
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Compatibility { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string SellerId { get; set; } = string.Empty;
        public ApplicationUser? Seller { get; set; }
        public int StockQuantity { get; set; }

        // Stored as a comma-separated string (e.g., "S,M,L")
        public string? AvailableSizes { get; set; }

        // Navigation property for the gallery table
        public List<ProductImage> AdditionalImages { get; set; } = new List<ProductImage>();
        public bool IsDeleted { get; set; } = false;
    }

    public class ProductImage
    {
        public int Id { get; set; }
        public string Url { get; set; } = string.Empty;
        public int PartId { get; set; }
    }
}