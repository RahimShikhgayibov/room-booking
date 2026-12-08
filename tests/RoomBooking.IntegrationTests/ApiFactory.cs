using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace RoomBooking.IntegrationTests;

/// <summary>
/// Testlər üçün real PostgreSQL (Docker konteynerində, Testcontainers) + yaddaşda işləyən API.
/// Bütün test sinifləri bir konteyneri paylaşır (IntegrationCollection).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("roombooking_tests")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Program.cs connection string-i Build()-dən ƏVVƏL oxuyur; environment variable o anda artıq görünür.
        Environment.SetEnvironmentVariable("ConnectionStrings__Postgres", _postgres.GetConnectionString());
        _ = Server; // API-ni işə salır, miqrasiyalar burada tətbiq olunur
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
    }
}

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "integration";
}
