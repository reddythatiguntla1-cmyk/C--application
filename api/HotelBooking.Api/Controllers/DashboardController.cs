using HotelBooking.Api.Data;
using HotelBooking.Api.Models;
using HotelBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(HotelDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct)
    {
        var today = BookingRules.Today();
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        var occupiedRoomIds = db.Bookings
            .Where(b => (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn) &&
                        b.CheckIn <= today && b.CheckOut > today)
            .Select(b => b.RoomId);

        var totalRooms = await db.Rooms.CountAsync(ct);
        var availableTonight = await db.Rooms.CountAsync(
            r => r.Status == RoomStatus.Available && !occupiedRoomIds.Contains(r.Id), ct);
        var occupiedTonight = await occupiedRoomIds.Distinct().CountAsync(ct);
        var checkInsToday = await db.Bookings.CountAsync(
            b => b.Status == BookingStatus.Confirmed && b.CheckIn == today, ct);
        var checkOutsToday = await db.Bookings.CountAsync(
            b => b.Status == BookingStatus.CheckedIn && b.CheckOut == today, ct);
        var upcoming = await db.Bookings.CountAsync(
            b => b.Status == BookingStatus.Confirmed && b.CheckIn > today, ct);
        var revenue = await db.Bookings
            .Where(b => b.Status != BookingStatus.Cancelled && b.CheckIn >= monthStart && b.CheckIn < nextMonthStart)
            .SumAsync(b => b.TotalAmount, ct);
        var recent = await db.Bookings.AsNoTracking()
            .OrderByDescending(b => b.CreatedAtUtc)
            .Take(6)
            .Select(BookingDto.Projection)
            .ToListAsync(ct);

        return new DashboardDto(totalRooms, availableTonight, occupiedTonight, checkInsToday,
            checkOutsToday, upcoming, revenue, recent);
    }
}
