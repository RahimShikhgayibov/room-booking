using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RoomBooking.Modules.Reservations.Application;
using RoomBooking.Modules.Users.Contracts;

namespace RoomBooking.Modules.Reservations.Api;

internal sealed record CreateReservationRequest(
    Guid RoomId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Attendees,
    string? Purpose);

internal static class ReservationsEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reservations").WithTags("Reservations");

        group.MapPost("/", CreateAsync);
        group.MapGet("/mine", ListMineAsync);
        group.MapGet("/{id:guid}", GetByIdAsync);
        group.MapPost("/{id:guid}/cancel", CancelAsync);

        // Otağın cədvəli Reservations modulundadır, çünki məlumat rezervlərdir.
        app.MapGet("/api/rooms/{roomId:guid}/reservations", GetRoomScheduleAsync).WithTags("Reservations");
    }

    private static async Task<IResult> CreateAsync(
        CreateReservationRequest request,
        ICurrentUserProvider currentUser,
        ReservationService service,
        CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        var command = new CreateReservationCommand(request.RoomId, request.StartsAt, request.EndsAt, request.Attendees, request.Purpose);
        var created = await service.CreateAsync(command, caller, ct);
        return Results.Created($"/api/reservations/{created.Id}", created);
    }

    private static async Task<IResult> ListMineAsync(ICurrentUserProvider currentUser, ReservationService service, CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        return Results.Ok(await service.ListMineAsync(caller, ct));
    }

    private static async Task<IResult> GetByIdAsync(Guid id, ICurrentUserProvider currentUser, ReservationService service, CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        return Results.Ok(await service.GetAsync(id, caller, ct));
    }

    private static async Task<IResult> CancelAsync(Guid id, ICurrentUserProvider currentUser, ReservationService service, CancellationToken ct)
    {
        var caller = await currentUser.GetRequiredAsync(ct);
        return Results.Ok(await service.CancelAsync(id, caller, ct));
    }

    private static async Task<IResult> GetRoomScheduleAsync(
        Guid roomId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        ICurrentUserProvider currentUser,
        ReservationService service,
        CancellationToken ct)
    {
        _ = await currentUser.GetRequiredAsync(ct);
        return Results.Ok(await service.GetRoomScheduleAsync(roomId, from, to, ct));
    }
}
