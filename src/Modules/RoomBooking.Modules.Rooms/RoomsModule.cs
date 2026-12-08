using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Modules.Rooms.Api;
using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Rooms.Data;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Rooms;

/// <summary>Rooms modulunun giriş nöqtəsi.</summary>
public static class RoomsModule
{
    public static IServiceCollection AddRoomsModule(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<RoomsDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", RoomsDbContext.Schema))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IRoomCatalog, RoomCatalog>();
        services.AddScoped<IModuleDatabase>(sp => new EfModuleDatabase<RoomsDbContext>("rooms", sp.GetRequiredService<RoomsDbContext>()));
        return services;
    }

    public static IEndpointRouteBuilder MapRoomsEndpoints(this IEndpointRouteBuilder app)
    {
        RoomsEndpoints.Map(app);
        return app;
    }
}
