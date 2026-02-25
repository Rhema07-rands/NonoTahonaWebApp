// Models/CartItem.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NonoTahonaWebApp.Models
{
    public class CartItem
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; } // Primary key for the CartItem itself

        [Column("product_id")]
        public int ProductId { get; set; } // Foreign Key to Product

        [ForeignKey("ProductId")]
        public Product Product { get; set; } = null!; // Navigation property to the Product details

        [Column("cart_id")]
        public int CartId { get; set; } // Foreign Key to Cart

        [ForeignKey("CartId")]
        public Cart Cart { get; set; } = null!; // Navigation property to the parent Cart

        [Required(ErrorMessage = "Quantity is required.")]
        [Range(1, 1000, ErrorMessage = "Quantity must be between 1 and 1000.")] // Increased max quantity
        public int Quantity { get; set; }

        // Note: Total is calculated in the view or controller, not stored here.
        // Product details (Name, Price, ImageUrl) are accessed via the 'Product' navigation property.
    }
}
