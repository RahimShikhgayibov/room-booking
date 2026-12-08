using RoomBooking.Modules.Reservations.Domain;
using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.UnitTests.Reservations;

/// <summary>Çətin hissənin hər qaydası (R1–R7) üçün ən azı bir test.</summary>
public class ReservationRulesTests
{
    private static void Act(
        DateTimeOffset start,
        DateTimeOffset end,
        int attendees = 10,
        string? purpose = "Seminar",
        RoomInfo? room = null,
        UserInfo? user = null) =>
        ReservationRules.EnsureCanCreate(start, end, attendees, purpose, room ?? TestData.Classroom(), user ?? TestData.Student(), TestData.Now);

    [Fact]
    public void Valid_reservation_passes_all_rules()
    {
        var exception = Record.Exception(() => Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11)));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(11, 10)] // bitmə başlamadan əvvəldir
    [InlineData(10, 10)] // sıfır müddət
    public void R1_end_must_be_after_start(int startHour, int endHour)
    {
        var ex = Assert.Throws<ValidationException>(() => Act(TestData.TomorrowAt(startHour), TestData.TomorrowAt(endHour)));

        Assert.Equal("reservation.invalid_range", ex.Code);
    }

    [Fact]
    public void R2_cannot_reserve_in_the_past()
    {
        var yesterday = TestData.Now.AddDays(-1);

        var ex = Assert.Throws<ValidationException>(() => Act(yesterday, yesterday.AddHours(1)));

        Assert.Equal("reservation.in_past", ex.Code);
    }

    [Fact]
    public void R2_reservation_starting_exactly_now_is_allowed()
    {
        var exception = Record.Exception(() => Act(TestData.Now, TestData.Now.AddHours(1)));

        Assert.Null(exception);
    }

    [Fact]
    public void R3_start_must_align_to_15_minute_slot()
    {
        var ex = Assert.Throws<ValidationException>(() => Act(TestData.TomorrowAt(10, 10), TestData.TomorrowAt(11)));

        Assert.Equal("reservation.not_aligned", ex.Code);
    }

    [Fact]
    public void R3_end_must_align_to_15_minute_slot()
    {
        var ex = Assert.Throws<ValidationException>(() => Act(TestData.TomorrowAt(10), TestData.TomorrowAt(10, 50)));

        Assert.Equal("reservation.not_aligned", ex.Code);
    }

    [Fact]
    public void R3_seconds_are_not_allowed()
    {
        var start = TestData.TomorrowAt(10).AddSeconds(30);

        var ex = Assert.Throws<ValidationException>(() => Act(start, TestData.TomorrowAt(11)));

        Assert.Equal("reservation.not_aligned", ex.Code);
    }

    [Fact]
    public void R4_exactly_four_hours_is_allowed()
    {
        var exception = Record.Exception(() => Act(TestData.TomorrowAt(10), TestData.TomorrowAt(14)));

        Assert.Null(exception);
    }

    [Fact]
    public void R4_longer_than_four_hours_is_rejected()
    {
        var ex = Assert.Throws<ValidationException>(() => Act(TestData.TomorrowAt(10), TestData.TomorrowAt(14, 15)));

        Assert.Equal("reservation.too_long", ex.Code);
    }

    [Fact]
    public void R5_inactive_room_cannot_be_reserved()
    {
        var ex = Assert.Throws<ConflictException>(() =>
            Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11), room: TestData.Classroom(isActive: false)));

        Assert.Equal("reservation.room_inactive", ex.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(31)] // tutum 30-dur
    public void R6_attendees_must_fit_room_capacity(int attendees)
    {
        var ex = Assert.Throws<ValidationException>(() =>
            Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11), attendees, room: TestData.Classroom(capacity: 30)));

        Assert.Equal("reservation.capacity", ex.Code);
    }

    [Fact]
    public void R6_attendees_equal_to_capacity_is_allowed()
    {
        var exception = Record.Exception(() =>
            Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11), attendees: 30, room: TestData.Classroom(capacity: 30)));

        Assert.Null(exception);
    }

    [Fact]
    public void R7_student_cannot_reserve_laboratory()
    {
        var ex = Assert.Throws<ForbiddenException>(() =>
            Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11), room: TestData.Lab(), user: TestData.Student()));

        Assert.Equal("reservation.lab_staff_only", ex.Code);
    }

    [Fact]
    public void R7_staff_can_reserve_laboratory()
    {
        var exception = Record.Exception(() =>
            Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11), room: TestData.Lab(), user: TestData.Staff()));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Purpose_is_required(string? purpose)
    {
        var ex = Assert.Throws<ValidationException>(() => Act(TestData.TomorrowAt(10), TestData.TomorrowAt(11), purpose: purpose));

        Assert.Equal("reservation.purpose_invalid", ex.Code);
    }
}
