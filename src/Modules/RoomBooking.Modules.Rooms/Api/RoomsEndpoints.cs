using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Rooms.Data;
using RoomBooking.Modules.Rooms.Domain;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Rooms.Api;

internal sealed record CreateRoomRequest(string? Name, RoomType Type, int Capacity);

internal static class RoomsEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/rooms").WithTags("Rooms");

        group.MapPost("/", CreateAsync);
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetByIdAsync);
        group.MapPost("/{id:guid}/deactivate", DeactivateAsync);
    }

    private static async Task<IResult> CreateAsync(
        CreateRoomRequest request,
        ICurrentUserProvider currentUser,
        RoomsDbContext db,
        TimeProvider clock,
        ILogger<RoomsDbContext> logger,
        CancellationToken ct)
    {
        await RequireAdminAsync(currentUser, ct);

        var room = Room.Create(request.Name, request.Type, request.Capacity, clock.GetUtcNow());
        if (await db.Rooms.AnyAsync(r => r.Name == room.Name, ct))
        {
            throw new ConflictException("room.name_taken", "Bu adda otaq artıq var.");
        }

        db.Rooms.Add(room);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Eyni anda iki eyni sorğu: yuxarıdakı yoxlamanı ikisi də keçdi, unikal indeks ikincisini dayandırdı.
            throw new ConflictException("room.name_taken", "Bu adda otaq artıq var.");
        }

        logger.LogInformation("Room {RoomId} '{RoomName}' created", room.Id, room.Name);
        return Results.Created($"/api/rooms/{room.Id}", room.ToInfo());
    }

    private static async Task<IResult> ListAsync(RoomsDbContext db, RoomType? type, CancellationToken ct)
    {
        var query = db.Rooms.AsNoTracking().Where(r => r.IsActive);
        if (type is not null)
        {
            query = query.Where(r => r.Type == type);
        }

        var rooms = await query.OrderBy(r => r.Name).ToListAsync(ct);
        return Results.Ok(rooms.Select(r => r.ToInfo()));
    }

    private static async Task<IResult> GetByIdAsync(Guid id, IRoomCatalog catalog, CancellationToken ct)
    {
        var room = await catalog.FindAsync(id, ct)
            ?? throw new NotFoundException("room.not_found", "Otaq tapılmadı.");
        return Results.Ok(room);
    }

    private static async Task<IResult> DeactivateAsync(
        Guid id,
        ICurrentUserProvider currentUser,
        RoomsDbContext db,
        ILogger<RoomsDbContext> logger,
        CancellationToken ct)
    {
        await RequireAdminAsync(currentUser, ct);

        var room = await db.Rooms.SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("room.not_found", "Otaq tapılmadı.");
        room.Deactivate();
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Room {RoomId} deactivated", room.Id);
        return Results.Ok(room.ToInfo());
    }

    private static async Task RequireAdminAsync(ICurrentUserProvider currentUser, CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        if (!caller.IsAdmin)
        {
            throw new ForbiddenException("room.admin_only", "Otaqları yalnız admin idarə edə bilər.");
        }
    }
}
