// Data/ApplicationDbContext.cs
using Microsoft.EntityFrameworkCore;
using NonoTahonaWebApp.Models;

namespace NonoTahonaWebApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Cart> Carts { get; set; } // Ensure Cart is here for persistent cart
        public DbSet<CartItem> CartItems { get; set; } // Ensure CartItem is here for persistent cart
        public DbSet<AppSetting> AppSettings { get; set; } // NEW: DbSet for application settings

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Cart and CartItem relationships if not already done via conventions
            modelBuilder.Entity<Cart>()
                .HasMany(c => c.CartItems)
                .WithOne(ci => ci.Cart)
                .HasForeignKey(ci => ci.CartId)
                .OnDelete(DeleteBehavior.Cascade); // If a cart is deleted, its items are deleted

            modelBuilder.Entity<CartItem>()
                .HasOne(ci => ci.Product)
                .WithMany() // Product can be in many cart items, but CartItem has one Product
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent deleting a product if it's in a cart item
        }
    }
}
