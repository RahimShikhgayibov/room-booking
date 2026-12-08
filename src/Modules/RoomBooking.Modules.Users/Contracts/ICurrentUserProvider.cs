namespace RoomBooking.Modules.Users.Contracts;

/// <summary>
/// Sorğunu göndərən istifadəçini qaytarır.
/// Sadələşdirmə (ADR-0003): istifadəçi "X-User-Id" başlığı ilə tanıdılır, parol/JWT yoxdur.
/// </summary>
public interface ICurrentUserProvider
{
    public const string HeaderName = "X-User-Id";

    /// <summary>İstifadəçini qaytarır; tapılmasa UnauthorizedException atır.</summary>
    Task<UserInfo> GetRequiredAsync(CancellationToken cancellationToken);
}
