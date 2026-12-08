namespace RoomBooking.Modules.Rooms.Contracts;

/// <summary>Rooms modulunun açıq interfeysi: otağı id-yə görə tapmaq.</summary>
public interface IRoomCatalog
{
    Task<RoomInfo?> FindAsync(Guid roomId, CancellationToken cancellationToken);
}
