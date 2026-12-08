namespace RoomBooking.SharedKernel;

/// <summary>
/// Biznes qaydası pozulanda atılan xətaların bazası.
/// API qatı (ExceptionHandler) bu tipə görə HTTP status kodu seçir.
/// </summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    /// <summary>Maşın oxuya biləcəyi qısa kod, məs. "reservation.overlap".</summary>
    public string Code { get; } = code;
}

/// <summary>Giriş məlumatı səhvdir → 400.</summary>
public sealed class ValidationException(string code, string message) : DomainException(code, message);

/// <summary>Axtarılan obyekt yoxdur → 404.</summary>
public sealed class NotFoundException(string code, string message) : DomainException(code, message);

/// <summary>Sistemin hazırkı vəziyyəti ilə ziddiyyət (məs. otaq artıq tutulub) → 409.</summary>
public sealed class ConflictException(string code, string message) : DomainException(code, message);

/// <summary>İstifadəçi tanınmır (X-User-Id yoxdur və ya səhvdir) → 401.</summary>
public sealed class UnauthorizedException(string code, string message) : DomainException(code, message);

/// <summary>İstifadəçi tanınır, amma bu əməliyyata icazəsi yoxdur → 403.</summary>
public sealed class ForbiddenException(string code, string message) : DomainException(code, message);
