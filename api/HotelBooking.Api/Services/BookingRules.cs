namespace HotelBooking.Api.Services;

public static class BookingRules
{
    private const string HotelTimeZone = "Asia/Kolkata";
    private const int MaxNights = 60;

    public static DateOnly Today()
    {
        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(HotelTimeZone);
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return DateOnly.FromDateTime(DateTime.UtcNow);
        }
    }

    /// <summary>Returns an error message when the stay is invalid, otherwise null.</summary>
    public static string? ValidateStay(DateOnly checkIn, DateOnly checkOut, int guests)
    {
        if (checkOut <= checkIn) return "Check-out must be after check-in.";
        if (checkIn < Today()) return "Check-in date cannot be in the past.";
        if (checkOut.DayNumber - checkIn.DayNumber > MaxNights) return $"Maximum stay is {MaxNights} nights.";
        if (guests < 1) return "At least one guest is required.";
        return null;
    }
}
