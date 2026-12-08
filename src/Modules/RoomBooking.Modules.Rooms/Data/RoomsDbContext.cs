using Microsoft.EntityFrameworkCore;
using RoomBooking.Modules.Rooms.Domain;

namespace RoomBooking.Modules.Rooms.Data;

internal sealed class RoomsDbContext(DbContextOptions<RoomsDbContext> options) : DbContext(options)
{
    public const string Schema = "rooms";

    public DbSet<Room> Rooms => Set<Room>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Room>(room =>
        {
            room.HasKey(r => r.Id);
            room.Property(r => r.Name).HasMaxLength(Room.MaxNameLength).IsRequired();
            room.HasIndex(r => r.Name).IsUnique();
            room.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
            room.ToTable(t => t.HasCheckConstraint("ck_rooms_capacity", $"capacity BETWEEN 1 AND {Room.MaxCapacity}"));
        });
    }
}
