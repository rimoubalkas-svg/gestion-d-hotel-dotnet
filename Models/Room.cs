using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required]
        public string RoomId { get; set; } = string.Empty; // e.g., "A1", "C4", "B7"

        [Required]
        public string RoomName { get; set; } = string.Empty; // e.g., "Room A1"

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Price must be greater than 0")]
        public int PricePerNight { get; set; }

        [Required]
        public string Category { get; set; } = string.Empty; // Premium, Comfort, Luxurious Suite, Deluxe, Standard, Luxury Suite

        [Required]
        public string Image { get; set; } = string.Empty; // e.g., "room1.jpg"

        [Required]
        public string Status { get; set; } = "available"; // "available", "occupied", or "maintenance"

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

