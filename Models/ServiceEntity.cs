using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class ServiceEntity
    {
        public int Id { get; set; }

        [Required]
        public string ServiceId { get; set; } = string.Empty; // Unique identifier like "chef-table"

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Image { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
        public decimal Price { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

