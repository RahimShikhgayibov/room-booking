using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Reservations.Domain;

/// <summary>
/// ÇƏTİN HİSSƏ: rezerv qaydaları. Bazaya getmir, ona görə unit testlə tam yoxlanır.
/// Qaydaların nömrələri docs/requirements.md-dəki R1–R8 ilə eynidir.
/// Üst-üstə düşmə qaydası (R8) burada yoxlanmır: o, bazada constraint ilə qorunur (ADR-0004).
/// </summary>
internal static class ReservationRules
{
    public static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);
    public const int MaxPurposeLength = 200;

    public static void EnsureCanCreate(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int attendees,
        string? purpose,
        RoomInfo room,
        UserInfo user,
        DateTimeOffset now)
    {
        // R1: bitmə vaxtı başlamadan sonra olmalıdır
        if (endsAt <= startsAt)
        {
            throw new ValidationException("reservation.invalid_range", "Bitmə vaxtı başlama vaxtından sonra olmalıdır.");
        }

        // R2: keçmişə rezerv olmaz
        if (startsAt < now)
        {
            throw new ValidationException("reservation.in_past", "Keçmiş vaxta rezerv etmək olmaz.");
        }

        // R3: vaxtlar 15 dəqiqəlik slotlara düşməlidir (10:00, 10:15, 10:30 ...)
        if (!IsAlignedToSlot(startsAt) || !IsAlignedToSlot(endsAt))
        {
            throw new ValidationException("reservation.not_aligned", "Başlama və bitmə vaxtı 15 dəqiqəlik slotlara düşməlidir.");
        }

        // R4: maksimum müddət 4 saat
        if (endsAt - startsAt > MaxDuration)
        {
            throw new ValidationException("reservation.too_long", $"Rezerv {MaxDuration.TotalHours} saatdan uzun ola bilməz.");
        }

        // R5: deaktiv otağa rezerv olmaz
        if (!room.IsActive)
        {
            throw new ConflictException("reservation.room_inactive", "Bu otaq istifadədən çıxarılıb.");
        }

        // R6: iştirakçı sayı 1 ilə otağın tutumu arasında olmalıdır
        if (attendees < 1 || attendees > room.Capacity)
        {
            throw new ValidationException("reservation.capacity", $"İştirakçı sayı 1 ilə {room.Capacity} arasında olmalıdır.");
        }

        // R7: laboratoriyanı tələbə rezerv edə bilməz
        if (room.Type == RoomType.Laboratory && user.Role == UserRole.Student)
        {
            throw new ForbiddenException("reservation.lab_staff_only", "Laboratoriyanı yalnız əməkdaş və admin rezerv edə bilər.");
        }

        var trimmedPurpose = purpose?.Trim() ?? string.Empty;
        if (trimmedPurpose.Length == 0 || trimmedPurpose.Length > MaxPurposeLength)
        {
            throw new ValidationException("reservation.purpose_invalid", $"Məqsəd boş ola bilməz və {MaxPurposeLength} simvoldan uzun olmamalıdır.");
        }
    }

    /// <summary>
    /// İki interval [start, end) üst-üstə düşürmü? Bitmə anı daxil deyil:
    /// 10:00–11:00 və 11:00–12:00 üst-üstə DÜŞMÜR (ardıcıl rezerv olar).
    /// Bazadakı tstzrange(..., '[)') constraint-i də eyni məntiqlə işləyir.
    /// </summary>
    public static bool Overlaps(DateTimeOffset startA, DateTimeOffset endA, DateTimeOffset startB, DateTimeOffset endB) =>
        startA < endB && startB < endA;

    private static bool IsAlignedToSlot(DateTimeOffset value) => value.UtcTicks % SlotLength.Ticks == 0;
}
