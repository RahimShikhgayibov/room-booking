using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using RoomBooking.Modules.Reservations.Contracts;
using RoomBooking.Modules.Reservations.Data;
using RoomBooking.Modules.Reservations.Domain;
using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Reservations.Application;

internal sealed record CreateReservationCommand(
    Guid RoomId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Attendees,
    string? Purpose);

internal sealed class ReservationService(
    ReservationsDbContext db,
    IRoomCatalog rooms,
    TimeProvider clock,
    ILogger<ReservationService> logger)
{
    public static readonly TimeSpan MaxScheduleWindow = TimeSpan.FromDays(31);

    public async Task<ReservationDto> CreateAsync(CreateReservationCommand command, UserInfo caller, CancellationToken ct)
    {
        var startsAt = command.StartsAt.ToUniversalTime();
        var endsAt = command.EndsAt.ToUniversalTime();

        var room = await rooms.FindAsync(command.RoomId, ct)
            ?? throw new NotFoundException("room.not_found", "Otaq tapılmadı.");

        ReservationRules.EnsureCanCreate(startsAt, endsAt, command.Attendees, command.Purpose, room, caller, clock.GetUtcNow());

        // R8, 1-ci səviyyə: istifadəçiyə aydın xəta vermək üçün əvvəlcədən yoxlayırıq.
        // Bu yoxlama TƏK BAŞINA kifayət deyil: iki sorğu eyni anda gəlsə, ikisi də "boşdur" görə bilər.
        var overlaps = await db.Reservations.AnyAsync(
            r => r.RoomId == room.Id
                 && r.Status == ReservationStatus.Active
                 && r.StartsAt < endsAt
                 && startsAt < r.EndsAt,
            ct);
        if (overlaps)
        {
            throw OverlapConflict(room.Id, startsAt, endsAt);
        }

        var reservation = new Reservation(room.Id, caller.Id, startsAt, endsAt, command.Attendees, command.Purpose!, clock.GetUtcNow());
        db.Reservations.Add(reservation);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ExclusionViolation,
            ConstraintName: ReservationsDbContext.NoOverlapConstraint,
        })
        {
            // R8, 2-ci səviyyə: paralel sorğu yuxarıdakı yoxlamanı keçdi, amma baza constraint-i onu dayandırdı.
            logger.LogWarning("Concurrent overlap blocked by database for room {RoomId}", room.Id);
            throw OverlapConflict(room.Id, startsAt, endsAt);
        }

        logger.LogInformation(
            "Reservation {ReservationId} created for room {RoomId} by {UserId} from {StartsAt} to {EndsAt}",
            reservation.Id, room.Id, caller.Id, startsAt, endsAt);
        return reservation.ToDto();
    }

    public async Task<ReservationDto> CancelAsync(Guid reservationId, UserInfo caller, CancellationToken ct)
    {
        var reservation = await db.Reservations.SingleOrDefaultAsync(r => r.Id == reservationId, ct)
            ?? throw new NotFoundException("reservation.not_found", "Rezerv tapılmadı.");

        reservation.Cancel(caller, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Reservation {ReservationId} cancelled by {UserId}", reservation.Id, caller.Id);
        return reservation.ToDto();
    }

    public async Task<ReservationDto> GetAsync(Guid reservationId, UserInfo caller, CancellationToken ct)
    {
        var reservation = await db.Reservations.AsNoTracking().SingleOrDefaultAsync(r => r.Id == reservationId, ct);

        // Başqasının rezervi üçün 404 qaytarırıq ki, mövcudluğu da bilinməsin.
        if (reservation is null || !reservation.CanBeViewedBy(caller))
        {
            throw new NotFoundException("reservation.not_found", "Rezerv tapılmadı.");
        }

        return reservation.ToDto();
    }

    public async Task<IReadOnlyList<ReservationDto>> ListMineAsync(UserInfo caller, CancellationToken ct)
    {
        var items = await db.Reservations.AsNoTracking()
            .Where(r => r.UserId == caller.Id)
            .OrderBy(r => r.StartsAt)
            .ToListAsync(ct);
        return items.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Otağın verilən aralıqdakı aktiv rezervləri (tutulmuş slotlar).</summary>
    public async Task<IReadOnlyList<ReservationDto>> GetRoomScheduleAsync(
        Guid roomId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        _ = await rooms.FindAsync(roomId, ct)
            ?? throw new NotFoundException("room.not_found", "Otaq tapılmadı.");

        var start = (from ?? clock.GetUtcNow()).ToUniversalTime();
        var end = (to ?? start.AddDays(7)).ToUniversalTime();
        if (end <= start || end - start > MaxScheduleWindow)
        {
            throw new ValidationException("schedule.invalid_window", $"Aralıq düzgün olmalı və {MaxScheduleWindow.TotalDays} gündən uzun olmamalıdır.");
        }

        var items = await db.Reservations.AsNoTracking()
            .Where(r => r.RoomId == roomId
                        && r.Status == ReservationStatus.Active
                        && r.StartsAt < end
                        && start < r.EndsAt)
            .OrderBy(r => r.StartsAt)
            .ToListAsync(ct);
        return items.Select(r => r.ToDto()).ToList();
    }

    private static ConflictException OverlapConflict(Guid roomId, DateTimeOffset startsAt, DateTimeOffset endsAt) =>
        new("reservation.overlap", $"Otaq {roomId} {startsAt:yyyy-MM-dd HH:mm}–{endsAt:HH:mm} (UTC) aralığında artıq tutulub.");
}
