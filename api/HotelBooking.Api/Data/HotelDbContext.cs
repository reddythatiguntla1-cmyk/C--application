using HotelBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Api.Data;

public class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Room>(e =>
        {
            e.HasIndex(r => r.RoomNumber).IsUnique();
            e.Property(r => r.RoomNumber).HasMaxLength(10);
            e.Property(r => r.RoomType).HasMaxLength(30);
            e.Property(r => r.PricePerNight).HasPrecision(10, 2);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Amenities).HasMaxLength(500);
        });

        modelBuilder.Entity<Guest>(e =>
        {
            e.HasIndex(g => g.Email).IsUnique();
            e.Property(g => g.FullName).HasMaxLength(120);
            e.Property(g => g.Email).HasMaxLength(200);
            e.Property(g => g.Phone).HasMaxLength(30);
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.Property(b => b.TotalAmount).HasPrecision(12, 2);
            e.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(b => new { b.RoomId, b.CheckIn, b.CheckOut });
            e.HasOne(b => b.Room).WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.Guest).WithMany(g => g.Bookings)
                .HasForeignKey(b => b.GuestId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
