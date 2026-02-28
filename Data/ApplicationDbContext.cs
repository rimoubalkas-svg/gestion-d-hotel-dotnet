using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using HotelManagement.Models;

namespace HotelManagement.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Room> Rooms { get; set; }
        public DbSet<ServiceEntity> Services { get; set; }
        public DbSet<ReservationEntity> Reservations { get; set; }
        public DbSet<SupportRequestEntity> SupportRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Add custom model configurations here if needed
            
            // Make RoomId unique
            builder.Entity<Room>()
                .HasIndex(r => r.RoomId)
                .IsUnique();

            // Make ServiceId unique
            builder.Entity<ServiceEntity>()
                .HasIndex(s => s.ServiceId)
                .IsUnique();

            // Make BookingReference unique
            builder.Entity<ReservationEntity>()
                .HasIndex(r => r.BookingReference)
                .IsUnique();
        }
    }
}
