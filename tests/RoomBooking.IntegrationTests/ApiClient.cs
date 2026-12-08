using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using RoomBooking.Modules.Reservations.Contracts;
using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Users;
using RoomBooking.Modules.Users.Contracts;

namespace RoomBooking.IntegrationTests;

/// <summary>Testləri qısa yazmaq üçün API ətrafında köməkçi.</summary>
public sealed class ApiClient(ApiFactory factory)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public HttpClient As(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(ICurrentUserProvider.HeaderName, userId.ToString());
        return client;
    }

    public HttpClient AsAdmin() => As(UsersModule.SeedAdminId);

    public HttpClient Anonymous() => factory.CreateClient();

    public async Task<UserInfo> CreateUserAsync(UserRole role)
    {
        var email = $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@uni.az";
        var response = await AsAdmin().PostAsJsonAsync("/api/users", new { fullName = $"Test {role}", email, role }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UserInfo>(Json))!;
    }

    public async Task<RoomInfo> CreateRoomAsync(RoomType type = RoomType.Classroom, int capacity = 30)
    {
        var response = await AsAdmin().PostAsJsonAsync("/api/rooms", new { name = $"R-{Guid.NewGuid():N}", type, capacity }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RoomInfo>(Json))!;
    }

    public static Task<HttpResponseMessage> ReserveAsync(
        HttpClient client, Guid roomId, DateTimeOffset start, DateTimeOffset end, int attendees = 10) =>
        client.PostAsJsonAsync(
            "/api/reservations",
            new { roomId, startsAt = start, endsAt = end, attendees, purpose = "Test" },
            Json);

    public static async Task<ReservationDto> ReadReservationAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ReservationDto>(Json))!;

    public static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    /// <summary>Gələcəkdə, 15 dəqiqəyə düzlənmiş vaxt: bu gündən 30 gün sonra, verilən saatda (UTC).</summary>
    public static DateTimeOffset FutureAt(int hour, int minute = 0)
    {
        var day = DateTimeOffset.UtcNow.Date.AddDays(30);
        return new DateTimeOffset(day.Year, day.Month, day.Day, hour, minute, 0, TimeSpan.Zero);
    }
}
