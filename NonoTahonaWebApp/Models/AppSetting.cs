// Models/AppSetting.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NonoTahonaWebApp.Models
{
    public class AppSetting
    {
        [Key]
        [StringLength(100)] // Key will be something like "ShippingFee"
        [Column("setting_key")]
        public string Key { get; set; } = null!;

        [Required]
        [StringLength(500)] // Value will be the shipping amount as a string
        [Column("setting_value")]
        public string Value { get; set; } = null!;

        [Column("description")]
        [StringLength(1000)]
        public string? Description { get; set; } // Optional description for the setting
    }
}
