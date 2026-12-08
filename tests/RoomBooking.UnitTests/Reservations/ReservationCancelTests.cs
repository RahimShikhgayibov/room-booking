using RoomBooking.Modules.Reservations.Contracts;
using RoomBooking.Modules.Reservations.Domain;
using RoomBooking.SharedKernel;

namespace RoomBooking.UnitTests.Reservations;

/// <summary>Ləğv qaydaları C1–C3.</summary>
public class ReservationCancelTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    private static Reservation NewReservation() =>
        new(Guid.NewGuid(), OwnerId, TestData.TomorrowAt(10), TestData.TomorrowAt(11), 5, "Seminar", TestData.Now);

    [Fact]
    public void Owner_can_cancel_before_start()
    {
        var reservation = NewReservation();

        reservation.Cancel(TestData.Student(OwnerId), TestData.Now);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(TestData.Now, reservation.CancelledAt);
        Assert.Equal(OwnerId, reservation.CancelledBy);
    }

    [Fact]
    public void C1_admin_can_cancel_someone_elses_reservation()
    {
        var reservation = NewReservation();

        reservation.Cancel(TestData.Admin(), TestData.Now);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
    }

    [Fact]
    public void C1_other_user_cannot_cancel()
    {
        var reservation = NewReservation();

        var ex = Assert.Throws<ForbiddenException>(() => reservation.Cancel(TestData.Staff(), TestData.Now));

        Assert.Equal("reservation.not_owner", ex.Code);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
    }

    [Fact]
    public void C2_cannot_cancel_twice()
    {
        var reservation = NewReservation();
        reservation.Cancel(TestData.Student(OwnerId), TestData.Now);

        var ex = Assert.Throws<ConflictException>(() => reservation.Cancel(TestData.Student(OwnerId), TestData.Now));

        Assert.Equal("reservation.already_cancelled", ex.Code);
    }

    [Fact]
    public void C3_cannot_cancel_after_start()
    {
        var reservation = NewReservation();

        var ex = Assert.Throws<ConflictException>(() =>
            reservation.Cancel(TestData.Student(OwnerId), TestData.TomorrowAt(10, 15)));

        Assert.Equal("reservation.already_started", ex.Code);
    }

    [Fact]
    public void C3_cannot_cancel_exactly_at_start()
    {
        var reservation = NewReservation();

        Assert.Throws<ConflictException>(() => reservation.Cancel(TestData.Student(OwnerId), TestData.TomorrowAt(10)));
    }
}
