using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Models;

namespace MotoNexus.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // --- Store & Inventory ---
        public DbSet<Part> Parts { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<CartItem> CartItems { get; set; }

        // --- Checkout & Sales ---
       public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        // --- Community ---
        public DbSet<ForumPost> ForumPosts { get; set; }
        public DbSet<ForumComment> ForumComments { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Forum
            builder.Entity<ForumPost>().HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ForumComment>().HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);

            // Part & Gallery
            builder.Entity<Part>().HasOne(p => p.Seller).WithMany().HasForeignKey(p => p.SellerId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ProductImage>().HasOne<Part>().WithMany(p => p.AdditionalImages).HasForeignKey(pi => pi.PartId).OnDelete(DeleteBehavior.Cascade);

            // --- THE ORDER FIX ---
            builder.Entity<Order>()
                .HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Order).WithMany(o => o.OrderItems).HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Part).WithMany().HasForeignKey(oi => oi.PartId)
                .OnDelete(DeleteBehavior.NoAction);

            // --- FIX DECIMAL WARNINGS ---
            builder.Entity<Part>().Property(p => p.Price).HasColumnType("decimal(18,2)");
            builder.Entity<CartItem>().Property(p => p.Price).HasColumnType("decimal(18,2)");
            builder.Entity<Order>().Property(p => p.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Entity<OrderItem>().Property(p => p.PriceAtPurchase).HasColumnType("decimal(18,2)");

            builder.Entity<Part>().Property(p => p.AvailableSizes).HasMaxLength(500);
        }
    }
}