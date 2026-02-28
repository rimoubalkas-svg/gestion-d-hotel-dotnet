namespace HotelManagement.Models
{
    public class SupportRequest
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty; // "predefined" or "custom"
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Pending"; // Pending, InProgress, Resolved
        public string? Response { get; set; }
    }
}

