using Microsoft.EntityFrameworkCore;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.Modules.Users.Domain;

namespace RoomBooking.Modules.Users.Data;

internal sealed class UsersDbContext(DbContextOptions<UsersDbContext> options) : DbContext(options)
{
    public const string Schema = "users";

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<User>(user =>
        {
            user.HasKey(u => u.Id);
            user.Property(u => u.FullName).HasMaxLength(User.MaxNameLength).IsRequired();
            user.Property(u => u.Email).HasMaxLength(320).IsRequired();
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            // İlk admin: sistemdə başqa istifadəçi yaratmaq üçün kimsə olmalıdır.
            user.HasData(new User(
                UsersModule.SeedAdminId,
                "System Admin",
                "admin@university.local",
                UserRole.Admin,
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
        });
    }
}
