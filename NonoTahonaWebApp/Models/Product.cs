// Models/Product.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NonoTahonaWebApp.Models
{
    public class Product
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Product Name is required.")]
        [StringLength(255, ErrorMessage = "Product Name cannot exceed 255 characters.")]
        [Column("name")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "Description is required.")]
        [Column("description")]
        public string Description { get; set; } = null!;

        [Required(ErrorMessage = "Price is required.")]
        [Column("price", TypeName = "decimal(18,2)")] // Specifies decimal precision for MySQL
        [Range(0.01, 99999.99, ErrorMessage = "Price must be between 0.01 and 99999.99")]
        [DataType(DataType.Currency)] 
        public decimal Price { get; set; }

        [Column("image_url")]
        [StringLength(500, ErrorMessage = "Image URL cannot exceed 500 characters.")]
        [Display(Name = "Image URL")]
        [DataType(DataType.ImageUrl)]
        public string? ImageUrl { get; set; } // Made nullable

        [Column("category")]
        [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters.")]
        public string Category { get; set; } = "Cake"; // Default category is "Cake"

        [Required]
        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
