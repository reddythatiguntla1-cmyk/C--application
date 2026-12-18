using HotelBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(HotelDbContext db)
    {
        if (await db.Rooms.AnyAsync())
        {
            return;
        }

        db.Rooms.AddRange(
            new Room { RoomNumber = "101", RoomType = "Single", Floor = 1, Capacity = 1, PricePerNight = 2500m, Amenities = "Wi-Fi, TV, Desk" },
            new Room { RoomNumber = "102", RoomType = "Double", Floor = 1, Capacity = 2, PricePerNight = 3500m, Amenities = "Wi-Fi, TV, Mini bar" },
            new Room { RoomNumber = "201", RoomType = "Double", Floor = 2, Capacity = 2, PricePerNight = 3800m, Amenities = "Wi-Fi, TV, Balcony" },
            new Room { RoomNumber = "202", RoomType = "Deluxe", Floor = 2, Capacity = 3, PricePerNight = 5200m, Amenities = "Wi-Fi, Smart TV, Bathtub, Mini bar" },
            new Room { RoomNumber = "301", RoomType = "Suite", Floor = 3, Capacity = 4, PricePerNight = 9000m, Amenities = "Living room, Jacuzzi, Butler service" },
            new Room { RoomNumber = "302", RoomType = "Family", Floor = 3, Capacity = 5, PricePerNight = 11000m, Amenities = "2 bedrooms, Kitchenette, Balcony" },
            new Room { RoomNumber = "303", RoomType = "Double", Floor = 3, Capacity = 2, PricePerNight = 3600m, Amenities = "Under renovation", Status = RoomStatus.Maintenance });

        await db.SaveChangesAsync();
    }
}
