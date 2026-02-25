// Models/User.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NonoTahonaWebApp.Models
{
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters.")]
        [Column("username")]
        public string Username { get; set; } = null!;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid Email Address.")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters.")]
        [Column("email")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(255, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        [Column("password_hash")] // This column stores the hashed password
        public string PasswordHash { get; set; } = null!; // Renamed from 'Password' to 'PasswordHash'

        [Required(ErrorMessage = "Role is required.")]
        [StringLength(20)]
        [Column("role")]
        public string Role { get; set; } = "User"; // Default role is "User"

        // Computed property for easier checking in views/controllers if a user is an admin
        [NotMapped] // This property is not mapped to a database column
        public bool IsAdmin => Role == "Admin";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("last_login")]
        public DateTime? LastLogin { get; set; } // Nullable, as it might not be set on creation
    }
}
