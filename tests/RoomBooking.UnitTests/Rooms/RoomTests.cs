using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Rooms.Domain;
using RoomBooking.SharedKernel;

namespace RoomBooking.UnitTests.Rooms;

public class RoomTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_trims_name_and_starts_active()
    {
        var room = Room.Create("  A-101  ", RoomType.Classroom, 30, Now);

        Assert.Equal("A-101", room.Name);
        Assert.True(room.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Name_is_required(string? name)
    {
        var ex = Assert.Throws<ValidationException>(() => Room.Create(name, RoomType.Classroom, 30, Now));

        Assert.Equal("room.name_invalid", ex.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public void Capacity_must_be_between_1_and_500(int capacity)
    {
        var ex = Assert.Throws<ValidationException>(() => Room.Create("A-101", RoomType.Classroom, capacity, Now));

        Assert.Equal("room.capacity_invalid", ex.Code);
    }

    [Fact]
    public void Deactivate_twice_is_conflict()
    {
        var room = Room.Create("A-101", RoomType.Classroom, 30, Now);
        room.Deactivate();

        var ex = Assert.Throws<ConflictException>(room.Deactivate);

        Assert.Equal("room.already_inactive", ex.Code);
    }
}
