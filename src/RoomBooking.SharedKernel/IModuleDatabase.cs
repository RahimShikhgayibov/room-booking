using Microsoft.EntityFrameworkCore;

namespace RoomBooking.SharedKernel;

/// <summary>
/// Hər modul öz bazasını (öz sxemini) bu interfeys vasitəsilə API-yə təqdim edir.
/// API başlayanda miqrasiyaları işə salır, /health isə bağlantını yoxlayır.
/// </summary>
public interface IModuleDatabase
{
    string ModuleName { get; }

    Task MigrateAsync(CancellationToken cancellationToken);

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}

/// <summary>IModuleDatabase-in EF Core üçün ümumi reallaşdırması.</summary>
public sealed class EfModuleDatabase<TContext>(string moduleName, TContext context) : IModuleDatabase
    where TContext : DbContext
{
    public string ModuleName { get; } = moduleName;

    public Task MigrateAsync(CancellationToken cancellationToken) =>
        context.Database.MigrateAsync(cancellationToken);

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        context.Database.CanConnectAsync(cancellationToken);
}
