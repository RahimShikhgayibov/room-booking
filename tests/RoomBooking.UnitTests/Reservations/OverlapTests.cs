using RoomBooking.Modules.Reservations.Domain;

namespace RoomBooking.UnitTests.Reservations;

/// <summary>R8: iki interval nə vaxt üst-üstə düşür. Mövcud rezerv: 10:00–12:00.</summary>
public class OverlapTests
{
    [Theory]
    [InlineData(9, 0, 10, 0, false)]   // tam əvvəl, toxunur (ardıcıl) -> olar
    [InlineData(12, 0, 13, 0, false)]  // tam sonra, toxunur (ardıcıl) -> olar
    [InlineData(8, 0, 9, 0, false)]    // tam ayrı
    [InlineData(9, 0, 10, 15, true)]   // başlanğıca girir
    [InlineData(11, 45, 13, 0, true)]  // sona girir
    [InlineData(10, 30, 11, 0, true)]  // içindədir
    [InlineData(9, 0, 13, 0, true)]    // tam əhatə edir
    [InlineData(10, 0, 12, 0, true)]   // eynidir
    public void Overlaps_uses_half_open_intervals(int startH, int startM, int endH, int endM, bool expected)
    {
        var existingStart = TestData.TomorrowAt(10);
        var existingEnd = TestData.TomorrowAt(12);

        var result = ReservationRules.Overlaps(
            TestData.TomorrowAt(startH, startM), TestData.TomorrowAt(endH, endM), existingStart, existingEnd);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Overlaps_is_symmetric()
    {
        var a = (TestData.TomorrowAt(10), TestData.TomorrowAt(11));
        var b = (TestData.TomorrowAt(10, 30), TestData.TomorrowAt(12));

        Assert.Equal(
            ReservationRules.Overlaps(a.Item1, a.Item2, b.Item1, b.Item2),
            ReservationRules.Overlaps(b.Item1, b.Item2, a.Item1, a.Item2));
    }
}
