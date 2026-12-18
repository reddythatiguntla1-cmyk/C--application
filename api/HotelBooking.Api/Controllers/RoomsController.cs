using HotelBooking.Api.Data;
using HotelBooking.Api.Models;
using HotelBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(HotelDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RoomDto>>> GetAll([FromQuery] string? type, CancellationToken ct)
    {
        var query = db.Rooms.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(r => r.RoomType == type);
        }

        return await query.OrderBy(r => r.RoomNumber).Select(RoomDto.Projection).ToListAsync(ct);
    }

    [HttpGet("available")]
    public async Task<ActionResult<List<RoomDto>>> GetAvailable(
        [FromQuery] DateOnly checkIn, [FromQuery] DateOnly checkOut, [FromQuery] int guests = 1, CancellationToken ct = default)
    {
        var error = BookingRules.ValidateStay(checkIn, checkOut, guests);
        if (error is not null)
        {
            return BadRequest(new { error });
        }

        return await db.Rooms.AsNoTracking()
            .Where(r => r.Status == RoomStatus.Available && r.Capacity >= guests)
            .Where(r => !r.Bookings.Any(b =>
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn) &&
                b.CheckIn < checkOut && b.CheckOut > checkIn))
            .OrderBy(r => r.PricePerNight)
            .Select(RoomDto.Projection)
            .ToListAsync(ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomDto>> GetById(int id, CancellationToken ct)
    {
        var room = await db.Rooms.AsNoTracking().Where(r => r.Id == id).Select(RoomDto.Projection).FirstOrDefaultAsync(ct);
        if (room is null)
        {
            return NotFound();
        }

        return room;
    }

    [HttpPost]
    public async Task<ActionResult<RoomDto>> Create([FromBody] RoomRequest request, CancellationToken ct)
    {
        var error = Validate(request);
        if (error is not null)
        {
            return BadRequest(new { error });
        }

        if (await db.Rooms.AnyAsync(r => r.RoomNumber == request.RoomNumber.Trim(), ct))
        {
            return Conflict(new { error = $"Room {request.RoomNumber.Trim()} already exists." });
        }

        var room = new Room();
        Apply(room, request);
        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, ToDto(room));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RoomDto>> Update(int id, [FromBody] RoomRequest request, CancellationToken ct)
    {
        var room = await db.Rooms.FindAsync(new object[] { id }, ct);
        if (room is null)
        {
            return NotFound();
        }

        var error = Validate(request);
        if (error is not null)
        {
            return BadRequest(new { error });
        }

        if (await db.Rooms.AnyAsync(r => r.Id != id && r.RoomNumber == request.RoomNumber.Trim(), ct))
        {
            return Conflict(new { error = $"Room {request.RoomNumber.Trim()} already exists." });
        }

        Apply(room, request);
        await db.SaveChangesAsync(ct);
        return ToDto(room);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var room = await db.Rooms.FindAsync(new object[] { id }, ct);
        if (room is null)
        {
            return NotFound();
        }

        if (await db.Bookings.AnyAsync(b => b.RoomId == id, ct))
        {
            return Conflict(new { error = "Room has booking history. Set its status to Maintenance instead." });
        }

        db.Rooms.Remove(room);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string? Validate(RoomRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.RoomNumber)) return "Room number is required.";
        if (string.IsNullOrWhiteSpace(r.RoomType)) return "Room type is required.";
        if (r.Floor < 0) return "Floor cannot be negative.";
        if (r.Capacity < 1 || r.Capacity > 10) return "Capacity must be between 1 and 10.";
        if (r.PricePerNight <= 0) return "Price must be greater than zero.";
        return null;
    }

    private static void Apply(Room room, RoomRequest r)
    {
        room.RoomNumber = r.RoomNumber.Trim();
        room.RoomType = r.RoomType.Trim();
        room.Floor = r.Floor;
        room.Capacity = r.Capacity;
        room.PricePerNight = r.PricePerNight;
        room.Status = r.Status;
        room.Amenities = string.IsNullOrWhiteSpace(r.Amenities) ? null : r.Amenities.Trim();
    }

    private static RoomDto ToDto(Room r) =>
        new(r.Id, r.RoomNumber, r.RoomType, r.Floor, r.Capacity, r.PricePerNight, r.Status, r.Amenities);
}
