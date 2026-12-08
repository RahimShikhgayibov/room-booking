using Microsoft.AspNetCore.Http;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Users.Api;

internal sealed class CurrentUserProvider(IHttpContextAccessor httpContextAccessor, IUserDirectory directory)
    : ICurrentUserProvider
{
    public async Task<UserInfo> GetRequiredAsync(CancellationToken cancellationToken)
    {
        var header = httpContextAccessor.HttpContext?.Request.Headers[ICurrentUserProvider.HeaderName].ToString();
        if (!Guid.TryParse(header, out var userId))
        {
            throw new UnauthorizedException("auth.missing_user", $"'{ICurrentUserProvider.HeaderName}' başlığında düzgün istifadəçi id-si göndərin.");
        }

        return await directory.FindAsync(userId, cancellationToken)
            ?? throw new UnauthorizedException("auth.unknown_user", "Belə istifadəçi yoxdur.");
    }
}
