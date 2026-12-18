using System.Linq.Expressions;

namespace HotelBooking.Api.Models;

public record RoomDto(int Id, string RoomNumber, string RoomType, int Floor, int Capacity,
    decimal PricePerNight, RoomStatus Status, string? Amenities)
{
    public static readonly Expression<Func<Room, RoomDto>> Projection = r =>
        new RoomDto(r.Id, r.RoomNumber, r.RoomType, r.Floor, r.Capacity, r.PricePerNight, r.Status, r.Amenities);
}

public record RoomRequest(string RoomNumber, string RoomType, int Floor, int Capacity,
    decimal PricePerNight, RoomStatus Status, string? Amenities);

public record BookingDto(int Id, int RoomId, string RoomNumber, string GuestName, string GuestEmail,
    string GuestPhone, DateOnly CheckIn, DateOnly CheckOut, int Guests, decimal TotalAmount,
    BookingStatus Status, DateTime CreatedAtUtc)
{
    public static readonly Expression<Func<Booking, BookingDto>> Projection = b =>
        new BookingDto(b.Id, b.RoomId, b.Room.RoomNumber, b.Guest.FullName, b.Guest.Email, b.Guest.Phone,
            b.CheckIn, b.CheckOut, b.Guests, b.TotalAmount, b.Status, b.CreatedAtUtc);
}

public record BookingRequest(int RoomId, string GuestName, string GuestEmail, string GuestPhone,
    DateOnly CheckIn, DateOnly CheckOut, int Guests);

public record StatusRequest(BookingStatus Status);

public record DashboardDto(int TotalRooms, int RoomsAvailableTonight, int OccupiedTonight,
    int CheckInsToday, int CheckOutsToday, int UpcomingBookings, decimal RevenueThisMonth,
    IReadOnlyList<BookingDto> RecentBookings);
