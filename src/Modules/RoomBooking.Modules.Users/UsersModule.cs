using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Modules.Users.Api;
using RoomBooking.Modules.Users.Contracts;
using RoomBooking.Modules.Users.Data;
using RoomBooking.SharedKernel;

namespace RoomBooking.Modules.Users;

/// <summary>Users modulunun giriş nöqtəsi: API yalnız bu sinfi çağırır.</summary>
public static class UsersModule
{
    /// <summary>Miqrasiya ilə yaradılan ilk admin istifadəçinin id-si.</summary>
    public static readonly Guid SeedAdminId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public static IServiceCollection AddUsersModule(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<UsersDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", UsersDbContext.Schema))
            .UseSnakeCaseNamingConvention());

        services.AddHttpContextAccessor();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<ICurrentUserProvider, CurrentUserProvider>();
        services.AddScoped<IModuleDatabase>(sp => new EfModuleDatabase<UsersDbContext>("users", sp.GetRequiredService<UsersDbContext>()));
        return services;
    }

    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        UsersEndpoints.Map(app);
        return app;
    }
}
