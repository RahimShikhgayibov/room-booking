using Microsoft.EntityFrameworkCore;
using RoomBooking.Modules.Rooms.Contracts;

namespace RoomBooking.Modules.Rooms.Data;

internal sealed class RoomCatalog(RoomsDbContext db) : IRoomCatalog
{
    public async Task<RoomInfo?> FindAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var room = await db.Rooms.AsNoTracking().SingleOrDefaultAsync(r => r.Id == roomId, cancellationToken);
        return room?.ToInfo();
    }
}
