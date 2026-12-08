using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using RoomBooking.Modules.Reservations.Data;
using RoomBooking.Modules.Reservations.Domain;
using RoomBooking.Modules.Users.Contracts;

namespace RoomBooking.IntegrationTests;

/// <summary>
/// Tətbiqin yoxlamasını KEÇƏRƏK birbaşa bazaya yazırıq: constraint özü üst-üstə düşməni dayandırmalıdır.
/// Bu test göstərir ki, qorunma kodda unudulsa belə, baza səviyyəsində işləyir.
/// </summary>
[Collection(IntegrationCollection.Name)]
public class DatabaseConstraintTests(ApiFactory factory)
{
    [Fact]
    public async Task Database_rejects_overlapping_active_reservations_directly()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReservationsDbContext>();
        var roomId = Guid.NewGuid();
        var start = ApiClient.FutureAt(10);
        var now = DateTimeOffset.UtcNow;

        db.Reservations.Add(new Reservation(roomId, Guid.NewGuid(), start, start.AddHours(2), 5, "A", now));
        await db.SaveChangesAsync();
        db.Reservations.Add(new Reservation(roomId, Guid.NewGuid(), start.AddHours(1), start.AddHours(3), 5, "B", now));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        var pg = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal(PostgresErrorCodes.ExclusionViolation, pg.SqlState);
        Assert.Equal(ReservationsDbContext.NoOverlapConstraint, pg.ConstraintName);
    }

    [Fact]
    public async Task Database_allows_overlap_when_previous_is_cancelled()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReservationsDbContext>();
        var roomId = Guid.NewGuid();
        var start = ApiClient.FutureAt(10);
        var now = DateTimeOffset.UtcNow;
        var owner = new UserInfo(Guid.NewGuid(), "O", "o@uni.az", UserRole.Student);

        var first = new Reservation(roomId, owner.Id, start, start.AddHours(2), 5, "A", now);
        db.Reservations.Add(first);
        await db.SaveChangesAsync();
        first.Cancel(owner, now);
        await db.SaveChangesAsync();

        db.Reservations.Add(new Reservation(roomId, Guid.NewGuid(), start, start.AddHours(2), 5, "B", now));
        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Reservations.CountAsync(r => r.RoomId == roomId));
    }
}
