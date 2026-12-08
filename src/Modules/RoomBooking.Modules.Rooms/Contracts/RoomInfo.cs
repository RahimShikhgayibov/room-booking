namespace RoomBooking.Modules.Rooms.Contracts;

public enum RoomType
{
    Classroom = 0,
    Laboratory = 1,
}

/// <summary>Digər modulların otaq haqqında görə biləcəyi məlumat.</summary>
public sealed record RoomInfo(Guid Id, string Name, RoomType Type, int Capacity, bool IsActive);
