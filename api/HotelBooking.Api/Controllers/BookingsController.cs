using System.Data;
using HotelBooking.Api.Data;
using HotelBooking.Api.Models;
using HotelBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController(HotelDbContext db) : ControllerBase
{
    // Allowed status changes: Confirmed -> CheckedIn | Cancelled, CheckedIn -> CheckedOut.
    private static readonly Dictionary<BookingStatus, BookingStatus[]> AllowedTransitions = new()
    {
        [BookingStatus.Confirmed] = [BookingStatus.CheckedIn, BookingStatus.Cancelled],
        [BookingStatus.CheckedIn] = [BookingStatus.CheckedOut],
    };

    [HttpGet]
    public async Task<ActionResult<List<BookingDto>>> GetAll([FromQuery] BookingStatus? status, CancellationToken ct)
    {
        var query = db.Bookings.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        return await query.OrderByDescending(b => b.CheckIn).Select(BookingDto.Projection).ToListAsync(ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDto>> GetById(int id, CancellationToken ct)
    {
        var booking = await FindDto(id, ct);
        if (booking is null)
        {
            return NotFound();
        }

        return booking;
    }

    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create([FromBody] BookingRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.GuestName) || string.IsNullOrWhiteSpace(request.GuestEmail))
        {
            return BadRequest(new { error = "Guest name and email are required." });
        }

        var error = BookingRules.ValidateStay(request.CheckIn, request.CheckOut, request.Guests);
        if (error is not null)
        {
            return BadRequest(new { error });
        }

        var room = await db.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, ct);
        if (room is null)
        {
            return NotFound(new { error = "Room not found." });
        }

        if (room.Status != RoomStatus.Available)
        {
            return Conflict(new { error = $"Room {room.RoomNumber} is under maintenance." });
        }

        if (request.Guests > room.Capacity)
        {
            return BadRequest(new { error = $"Room {room.RoomNumber} fits at most {room.Capacity} guests." });
        }

        // Serializable isolation prevents two concurrent requests from double-booking the same room.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var clash = await db.Bookings.AnyAsync(b => b.RoomId == room.Id &&
            (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn) &&
            b.CheckIn < request.CheckOut && b.CheckOut > request.CheckIn, ct);
        if (clash)
        {
            return Conflict(new { error = "Room is already booked for the selected dates." });
        }

        var email = request.GuestEmail.Trim().ToLowerInvariant();
        var guest = await db.Guests.FirstOrDefaultAsync(g => g.Email == email, ct);
        if (guest is null)
        {
            guest = new Guest { Email = email };
            db.Guests.Add(guest);
        }

        guest.FullName = request.GuestName.Trim();
        guest.Phone = (request.GuestPhone ?? string.Empty).Trim();

        var nights = request.CheckOut.DayNumber - request.CheckIn.DayNumber;
        var booking = new Booking
        {
            Room = room,
            Guest = guest,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            Guests = request.Guests,
            TotalAmount = nights * room.PricePerNight,
        };
        db.Bookings.Add(booking);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var dto = await FindDto(booking.Id, ct);
        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, dto);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<BookingDto>> UpdateStatus(int id, [FromBody] StatusRequest request, CancellationToken ct)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null)
        {
            return NotFound();
        }

        var allowed = AllowedTransitions.TryGetValue(booking.Status, out var next) && next.Contains(request.Status);
        if (!allowed)
        {
            return BadRequest(new { error = $"Cannot change booking from {booking.Status} to {request.Status}." });
        }

        booking.Status = request.Status;
        await db.SaveChangesAsync(ct);
        var dto = await FindDto(id, ct);
        return dto is null ? NotFound() : dto;
    }

    private Task<BookingDto?> FindDto(int id, CancellationToken ct) =>
        db.Bookings.AsNoTracking().Where(b => b.Id == id).Select(BookingDto.Projection).FirstOrDefaultAsync(ct);
}
