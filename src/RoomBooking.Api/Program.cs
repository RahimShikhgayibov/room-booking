using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using RoomBooking.Api.Infrastructure;
using RoomBooking.Modules.Reservations;
using RoomBooking.Modules.Rooms;
using RoomBooking.Modules.Users;

var builder = WebApplication.CreateBuilder(args);

// Strukturlu loglar: hər sətir bir JSON obyektidir (vaxt, səviyyə, mesaj, sahələr).
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
    options.UseUtcTimestamp = true;
});

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres konfiqurasiya olunmayıb.");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddUsersModule(connectionString);
builder.Services.AddRoomsModule(connectionString);
builder.Services.AddReservationsModule(connectionString);

// Enum-lar JSON-da mətn kimi: "Laboratory", "Student" (1, 0 əvəzinə)
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

// Sıra vacibdir: log middleware ən xaricdədir ki, exception handler-in qoyduğu
// SON status kodunu (409, 403 ...) görsün. Əks halda xəta logda 200 kimi yazılardı.
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    await DatabaseMigrator.MigrateAllAsync(app.Services, app.Lifetime.ApplicationStopping);
}

// Sadə veb interfeys: wwwroot qovluğundakı statik fayllar ("/" ünvanı index.html-i açır).
// no-cache: brauzer hər dəfə faylın dəyişib-dəyişmədiyini soruşur, köhnə versiya görünmür.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache",
});

app.MapOpenApi();
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthResponseWriter.WriteAsync });
app.MapUsersEndpoints();
app.MapRoomsEndpoints();
app.MapReservationsEndpoints();

await app.RunAsync();

/// <summary>İnteqrasiya testləri (WebApplicationFactory) üçün görünən Program sinfi.</summary>
public partial class Program;
