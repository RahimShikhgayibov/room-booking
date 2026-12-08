namespace RoomBooking.Modules.Reservations.Contracts;

public enum ReservationStatus
{
    Active = 0,
    Cancelled = 1,
}

/// <summary>API-nin qaytardığı rezerv məlumatı.</summary>
public sealed record ReservationDto(
    Guid Id,
    Guid RoomId,
    Guid UserId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Attendees,
    string Purpose,
    ReservationStatus Status);
