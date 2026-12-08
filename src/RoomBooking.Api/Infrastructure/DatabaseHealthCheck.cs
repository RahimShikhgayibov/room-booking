using Microsoft.Extensions.Diagnostics.HealthChecks;
using RoomBooking.SharedKernel;

namespace RoomBooking.Api.Infrastructure;

/// <summary>Hər modulun bazasına qoşulmanı yoxlayır.</summary>
internal sealed class DatabaseHealthCheck(IEnumerable<IModuleDatabase> databases) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>();
        foreach (var database in databases)
        {
            data[database.ModuleName] = await database.CanConnectAsync(cancellationToken) ? "up" : "down";
        }

        return data.Values.All(v => (string)v == "up")
            ? HealthCheckResult.Healthy("Bütün modulların bazası əlçatandır.", data)
            : HealthCheckResult.Unhealthy("Bazaya qoşulmaq olmur.", data: data);
    }
}
