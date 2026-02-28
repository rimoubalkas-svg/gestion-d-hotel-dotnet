using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class SupportRequestEntity
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public string? UserName { get; set; }

        public string? UserEmail { get; set; }

        [Required]
        public string Message { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsConfirmed { get; set; } = false;

        public DateTime? ConfirmedAt { get; set; }

        public string? ConfirmedBy { get; set; } // Receptionniste ID or name

        public bool IsReadByClient { get; set; } = false; // Track if client has seen the confirmation
    }
}

