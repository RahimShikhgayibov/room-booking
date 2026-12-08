using System.Net.Mail;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Users.Domain;

internal sealed class User
{
    public const int MaxNameLength = 200;

    // EF Core üçün boş konstruktor
    private User()
    {
        FullName = string.Empty;
        Email = string.Empty;
    }

    internal User(Guid id, string fullName, string email, UserRole role, DateTimeOffset createdAt)
    {
        Id = id;
        FullName = fullName;
        Email = email;
        Role = role;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string FullName { get; private set; }

    public string Email { get; private set; }

    public UserRole Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Yoxlamalardan keçən yeni istifadəçi yaradır.</summary>
    public static User Create(string? fullName, string? email, UserRole role, DateTimeOffset now)
    {
        var name = fullName?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > MaxNameLength)
        {
            throw new ValidationException("user.name_invalid", $"Ad boş ola bilməz və {MaxNameLength} simvoldan uzun olmamalıdır.");
        }

        var normalizedEmail = email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!MailAddress.TryCreate(normalizedEmail, out _))
        {
            throw new ValidationException("user.email_invalid", "E-poçt ünvanı düzgün deyil.");
        }

        if (!Enum.IsDefined(role))
        {
            throw new ValidationException("user.role_invalid", "Rol düzgün deyil.");
        }

        return new User(Guid.NewGuid(), name, normalizedEmail, role, now);
    }

    public UserInfo ToInfo() => new(Id, FullName, Email, Role);
}
