namespace RoomBooking.Modules.Users.Contracts;

/// <summary>Users modulunun açıq interfeysi: istifadəçini id-yə görə tapmaq.</summary>
public interface IUserDirectory
{
    Task<UserInfo?> FindAsync(Guid userId, CancellationToken cancellationToken);
}
