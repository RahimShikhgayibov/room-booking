using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Rooms.Domain;

internal sealed class Room
{
    public const int MaxNameLength = 100;
    public const int MaxCapacity = 500;

    private Room()
    {
        Name = string.Empty;
    }

    private Room(Guid id, string name, RoomType type, int capacity, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Type = type;
        Capacity = capacity;
        IsActive = true;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public RoomType Type { get; private set; }

    public int Capacity { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Room Create(string? name, RoomType type, int capacity, DateTimeOffset now)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > MaxNameLength)
        {
            throw new ValidationException("room.name_invalid", $"Otaq adı boş ola bilməz və {MaxNameLength} simvoldan uzun olmamalıdır.");
        }

        if (capacity is < 1 or > MaxCapacity)
        {
            throw new ValidationException("room.capacity_invalid", $"Tutum 1 ilə {MaxCapacity} arasında olmalıdır.");
        }

        if (!Enum.IsDefined(type))
        {
            throw new ValidationException("room.type_invalid", "Otaq növü düzgün deyil.");
        }

        return new Room(Guid.NewGuid(), trimmed, type, capacity, now);
    }

    /// <summary>Otağı istifadədən çıxarır: yeni rezerv qəbul etmir.</summary>
    public void Deactivate()
    {
        if (!IsActive)
        {
            throw new ConflictException("room.already_inactive", "Otaq artıq deaktivdir.");
        }

        IsActive = false;
    }

    public RoomInfo ToInfo() => new(Id, Name, Type, Capacity, IsActive);
}
