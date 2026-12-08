using Microsoft.EntityFrameworkCore;
using RoomBooking.Modules.Users.Contracts;

namespace RoomBooking.Modules.Users.Data;

internal sealed class UserDirectory(UsersDbContext db) : IUserDirectory
{
    public async Task<UserInfo?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user?.ToInfo();
    }
}
