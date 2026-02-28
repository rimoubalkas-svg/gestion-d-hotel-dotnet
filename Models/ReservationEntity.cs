using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class ReservationEntity
    {
        public int Id { get; set; }

        [Required]
        public string BookingReference { get; set; } = string.Empty;

        [Required]
        public string UserId { get; set; } = string.Empty;

        public string? UserName { get; set; }

        public string? UserEmail { get; set; }

        [Required]
        public string RoomId { get; set; } = string.Empty;

        [Required]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        public string Image { get; set; } = string.Empty;

        [Required]
        public int PricePerNight { get; set; }

        [Required]
        public DateTime CheckInDate { get; set; }

        [Required]
        public DateTime CheckOutDate { get; set; }

        [Required]
        public int Nights { get; set; }

        [Required]
        public decimal TotalAmount { get; set; }

        public string? SpecialRequests { get; set; }

        public string? DuringStayNotes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string Status { get; set; } = "Active"; // Active, Cancelled
    }
}

