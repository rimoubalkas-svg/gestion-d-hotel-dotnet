namespace HotelManagement.Models
{
    public class Service
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string PriceDescription { get; set; } = string.Empty;
    }

    public class ServiceBooking
    {
        public string BookingReference { get; set; } = string.Empty;
        public string ServiceId { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string ReservationReference { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime BookingDate { get; set; } = DateTime.Now;
    }
}

