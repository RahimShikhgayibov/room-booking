using RoomBooking.Modules.Reservations.Contracts;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Reservations.Domain;

internal sealed class Reservation
{
    private Reservation()
    {
        Purpose = string.Empty;
    }

    public Reservation(
        Guid roomId,
        Guid userId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int attendees,
        string purpose,
        DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        RoomId = roomId;
        UserId = userId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Attendees = attendees;
        Purpose = purpose.Trim();
        Status = ReservationStatus.Active;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid RoomId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public int Attendees { get; private set; }

    public string Purpose { get; private set; }

    public ReservationStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public Guid? CancelledBy { get; private set; }

    /// <summary>Ləğv qaydaları C1–C3 (docs/requirements.md).</summary>
    public void Cancel(UserInfo caller, DateTimeOffset now)
    {
        // C1: yalnız rezervin sahibi və ya admin ləğv edə bilər
        if (caller.Id != UserId && !caller.IsAdmin)
        {
            throw new ForbiddenException("reservation.not_owner", "Bu rezervi yalnız sahibi və ya admin ləğv edə bilər.");
        }

        // C2: artıq ləğv olunmuş rezerv yenidən ləğv olunmur
        if (Status == ReservationStatus.Cancelled)
        {
            throw new ConflictException("reservation.already_cancelled", "Rezerv artıq ləğv olunub.");
        }

        // C3: başlamış və ya bitmiş rezerv ləğv olunmur
        if (now >= StartsAt)
        {
            throw new ConflictException("reservation.already_started", "Başlamış rezervi ləğv etmək olmaz.");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAt = now;
        CancelledBy = caller.Id;
    }

    public bool CanBeViewedBy(UserInfo caller) => caller.Id == UserId || caller.IsAdmin;

    public ReservationDto ToDto() => new(Id, RoomId, UserId, StartsAt, EndsAt, Attendees, Purpose, Status);
}
