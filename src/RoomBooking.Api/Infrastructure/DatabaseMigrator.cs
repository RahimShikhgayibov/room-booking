using RoomBooking.SharedKernel;

namespace RoomBooking.Api.Infrastructure;

/// <summary>Bütün modulların miqrasiyalarını ardıcıl tətbiq edir.</summary>
internal static class DatabaseMigrator
{
    public static async Task MigrateAllAsync(IServiceProvider services, CancellationToken ct)
    {
        await using var scope = services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseMigrator));

        foreach (var database in scope.ServiceProvider.GetServices<IModuleDatabase>())
        {
            logger.LogInformation("Applying migrations for module {Module}", database.ModuleName);
            await database.MigrateAsync(ct);
        }
    }
}
