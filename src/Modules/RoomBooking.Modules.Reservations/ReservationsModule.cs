using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Modules.Reservations.Api;
using RoomBooking.Modules.Reservations.Application;
using RoomBooking.Modules.Reservations.Data;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Reservations;

/// <summary>Reservations modulunun giriş nöqtəsi.</summary>
public static class ReservationsModule
{
    public static IServiceCollection AddReservationsModule(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ReservationsDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", ReservationsDbContext.Schema))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<ReservationService>();
        services.AddScoped<IModuleDatabase>(sp => new EfModuleDatabase<ReservationsDbContext>("reservations", sp.GetRequiredService<ReservationsDbContext>()));
        return services;
    }

    public static IEndpointRouteBuilder MapReservationsEndpoints(this IEndpointRouteBuilder app)
    {
        ReservationsEndpoints.Map(app);
        return app;
    }
}
