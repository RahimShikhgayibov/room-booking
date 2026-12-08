using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Users.Contracts;

namespace RoomBooking.UnitTests;

/// <summary>Testlərdə təkrarlanan obyektlər.</summary>
internal static class TestData
{
    /// <summary>Testlər üçün "indi": 2027-03-01 09:00 UTC.</summary>
    public static readonly DateTimeOffset Now = new(2027, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static UserInfo Student(Guid? id = null) => new(id ?? Guid.NewGuid(), "Student", "s@uni.az", UserRole.Student);

    public static UserInfo Staff(Guid? id = null) => new(id ?? Guid.NewGuid(), "Staff", "t@uni.az", UserRole.Staff);

    public static UserInfo Admin() => new(Guid.NewGuid(), "Admin", "a@uni.az", UserRole.Admin);

    public static RoomInfo Classroom(int capacity = 30, bool isActive = true) =>
        new(Guid.NewGuid(), "A-101", RoomType.Classroom, capacity, isActive);

    public static RoomInfo Lab() => new(Guid.NewGuid(), "Lab-1", RoomType.Laboratory, 20, true);

    /// <summary>Sabah saat 10:00 (UTC).</summary>
    public static DateTimeOffset TomorrowAt(int hour, int minute = 0) =>
        new(2027, 3, 2, hour, minute, 0, TimeSpan.Zero);
}
