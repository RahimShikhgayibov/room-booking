using Microsoft.EntityFrameworkCore;
using RoomBooking.Modules.Reservations.Domain;

namespace RoomBooking.Modules.Reservations.Data;

internal sealed class ReservationsDbContext(DbContextOptions<ReservationsDbContext> options) : DbContext(options)
{
    public const string Schema = "reservations";

    /// <summary>Üst-üstə düşməni qadağan edən constraint-in adı (miqrasiyada yaradılır).</summary>
    public const string NoOverlapConstraint = "ex_reservations_no_overlap";

    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.HasKey(r => r.Id);
            reservation.Property(r => r.Purpose).HasMaxLength(ReservationRules.MaxPurposeLength).IsRequired();
            reservation.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

            // Otağın cədvəlini və istifadəçinin rezervlərini tez tapmaq üçün
            reservation.HasIndex(r => new { r.RoomId, r.StartsAt });
            reservation.HasIndex(r => r.UserId);

            reservation.ToTable(t => t.HasCheckConstraint("ck_reservations_range", "ends_at > starts_at"));

            // Qeyd: room_id və user_id digər modulların sxeminə xarici açar (FK) DEYİL.
            // Modullar bir-birinin cədvəllərinə toxunmur, yalnız açıq interfeysləri çağırır (ADR-0001).
        });
    }
}
