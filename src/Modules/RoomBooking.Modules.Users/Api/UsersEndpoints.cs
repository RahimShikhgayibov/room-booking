using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.Modules.Users.Data;
using RoomBooking.Modules.Users.Domain;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Users.Api;

internal sealed record CreateUserRequest(string? FullName, string? Email, UserRole Role);

internal static class UsersEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Users");

        group.MapPost("/", CreateAsync);
        group.MapGet("/me", GetMeAsync);
        group.MapGet("/{id:guid}", GetByIdAsync);
    }

    private static async Task<IResult> CreateAsync(
        CreateUserRequest request,
        ICurrentUserProvider currentUser,
        UsersDbContext db,
        TimeProvider clock,
        ILogger<UsersDbContext> logger,
        CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        if (!caller.IsAdmin)
        {
            throw new ForbiddenException("user.admin_only", "İstifadəçini yalnız admin yarada bilər.");
        }

        var user = User.Create(request.FullName, request.Email, request.Role, clock.GetUtcNow());

        if (await db.Users.AnyAsync(u => u.Email == user.Email, ct))
        {
            throw new ConflictException("user.email_taken", "Bu e-poçt artıq qeydiyyatdadır.");
        }

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Eyni anda iki eyni sorğu: yuxarıdakı yoxlamanı ikisi də keçdi, unikal indeks ikincisini dayandırdı.
            throw new ConflictException("user.email_taken", "Bu e-poçt artıq qeydiyyatdadır.");
        }

        logger.LogInformation("User {UserId} created with role {Role} by {AdminId}", user.Id, user.Role, caller.Id);
        return Results.Created($"/api/users/{user.Id}", user.ToInfo());
    }

    private static async Task<IResult> GetMeAsync(ICurrentUserProvider currentUser, CancellationToken ct) =>
        Results.Ok(await currentUser.GetRequiredAsync(ct));

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        ICurrentUserProvider currentUser,
        IUserDirectory directory,
        CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        if (!caller.IsAdmin && caller.Id != id)
        {
            throw new ForbiddenException("user.forbidden", "Başqa istifadəçinin məlumatına yalnız admin baxa bilər.");
        }

        var user = await directory.FindAsync(id, ct)
            ?? throw new NotFoundException("user.not_found", "İstifadəçi tapılmadı.");
        return Results.Ok(user);
    }
}
