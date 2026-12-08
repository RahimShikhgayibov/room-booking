using System.Net;
using System.Text.Json;
using RoomBooking.Modules.Reservations.Contracts;
using RoomBooking.Modules.Rooms.Contracts;
using RoomBooking.Modules.Users.Contracts;

namespace RoomBooking.IntegrationTests;

/// <summary>Çətin hissənin API + real baza üzərində yoxlanması (docs/requirements.md, GWT ssenariləri).</summary>
[Collection(IntegrationCollection.Name)]
public class ReservationApiTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Fact]
    public async Task Free_slot_can_be_reserved()
    {
        var room = await _api.CreateRoomAsync();
        var student = await _api.CreateUserAsync(UserRole.Student);

        var response = await ApiClient.ReserveAsync(_api.As(student.Id), room.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ApiClient.ReadReservationAsync(response);
        Assert.Equal(ReservationStatus.Active, created.Status);
        Assert.Equal(student.Id, created.UserId);
    }

    [Fact]
    public async Task S1_overlapping_reservation_is_rejected_with_409()
    {
        var room = await _api.CreateRoomAsync();
        var first = await _api.CreateUserAsync(UserRole.Student);
        var second = await _api.CreateUserAsync(UserRole.Student);
        await ApiClient.ReserveAsync(_api.As(first.Id), room.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(12));

        var response = await ApiClient.ReserveAsync(_api.As(second.Id), room.Id, ApiClient.FutureAt(11), ApiClient.FutureAt(13));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("reservation.overlap", await ApiClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task S2_back_to_back_reservations_are_allowed()
    {
        var room = await _api.CreateRoomAsync();
        var user = await _api.CreateUserAsync(UserRole.Staff);
        var client = _api.As(user.Id);
        await ApiClient.ReserveAsync(client, room.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        var response = await ApiClient.ReserveAsync(client, room.Id, ApiClient.FutureAt(11), ApiClient.FutureAt(12));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Same_time_in_different_rooms_is_allowed()
    {
        var roomA = await _api.CreateRoomAsync();
        var roomB = await _api.CreateRoomAsync();
        var user = await _api.CreateUserAsync(UserRole.Staff);
        var client = _api.As(user.Id);
        await ApiClient.ReserveAsync(client, roomA.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        var response = await ApiClient.ReserveAsync(client, roomB.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task S3_concurrent_requests_for_same_slot_only_one_wins()
    {
        // Given: boş otaq və 20 fərqli istifadəçi
        var room = await _api.CreateRoomAsync();
        var users = new List<UserInfo>();
        for (var i = 0; i < 20; i++)
        {
            users.Add(await _api.CreateUserAsync(UserRole.Student));
        }

        // When: hamısı EYNİ ANDA eyni slotu istəyir
        using var gate = new SemaphoreSlim(0);
        var tasks = users.Select(async u =>
        {
            var client = _api.As(u.Id);
            await gate.WaitAsync();
            return await ApiClient.ReserveAsync(client, room.Id, ApiClient.FutureAt(14), ApiClient.FutureAt(15));
        }).ToList();
        gate.Release(users.Count);
        var responses = await Task.WhenAll(tasks);

        // Then: yalnız biri uğurlu, qalanları 409
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(users.Count - 1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var schedule = await _api.AsAdmin().GetStringAsync($"/api/rooms/{room.Id}/reservations?from={Uri.EscapeDataString(ApiClient.FutureAt(0).ToString("O"))}");
        Assert.Single(JsonDocument.Parse(schedule).RootElement.EnumerateArray());
    }

    [Fact]
    public async Task S4_cancelled_reservation_frees_the_slot()
    {
        var room = await _api.CreateRoomAsync();
        var owner = await _api.CreateUserAsync(UserRole.Student);
        var other = await _api.CreateUserAsync(UserRole.Student);
        var created = await ApiClient.ReadReservationAsync(
            await ApiClient.ReserveAsync(_api.As(owner.Id), room.Id, ApiClient.FutureAt(9), ApiClient.FutureAt(10)));

        var cancel = await _api.As(owner.Id).PostAsync($"/api/reservations/{created.Id}/cancel", null);
        var rebook = await ApiClient.ReserveAsync(_api.As(other.Id), room.Id, ApiClient.FutureAt(9), ApiClient.FutureAt(10));

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Created, rebook.StatusCode);
    }

    [Fact]
    public async Task S5_other_user_cannot_cancel_reservation()
    {
        var room = await _api.CreateRoomAsync();
        var owner = await _api.CreateUserAsync(UserRole.Student);
        var stranger = await _api.CreateUserAsync(UserRole.Staff);
        var created = await ApiClient.ReadReservationAsync(
            await ApiClient.ReserveAsync(_api.As(owner.Id), room.Id, ApiClient.FutureAt(16), ApiClient.FutureAt(17)));

        var response = await _api.As(stranger.Id).PostAsync($"/api/reservations/{created.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task S6_student_cannot_reserve_laboratory()
    {
        var lab = await _api.CreateRoomAsync(RoomType.Laboratory);
        var student = await _api.CreateUserAsync(UserRole.Student);

        var response = await ApiClient.ReserveAsync(_api.As(student.Id), lab.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("reservation.lab_staff_only", await ApiClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task Reservation_in_the_past_is_rejected_with_400()
    {
        var room = await _api.CreateRoomAsync();
        var user = await _api.CreateUserAsync(UserRole.Staff);
        var yesterday = DateTimeOffset.UtcNow.Date.AddDays(-1).AddHours(10);

        var response = await ApiClient.ReserveAsync(_api.As(user.Id), room.Id, yesterday, yesterday.AddHours(1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("reservation.in_past", await ApiClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task Request_without_user_header_is_401()
    {
        var room = await _api.CreateRoomAsync();

        var response = await ApiClient.ReserveAsync(_api.Anonymous(), room.Id, ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_room_is_404()
    {
        var user = await _api.CreateUserAsync(UserRole.Staff);

        var response = await ApiClient.ReserveAsync(_api.As(user.Id), Guid.NewGuid(), ApiClient.FutureAt(10), ApiClient.FutureAt(11));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Other_users_reservation_is_hidden_as_404()
    {
        var room = await _api.CreateRoomAsync();
        var owner = await _api.CreateUserAsync(UserRole.Student);
        var stranger = await _api.CreateUserAsync(UserRole.Student);
        var created = await ApiClient.ReadReservationAsync(
            await ApiClient.ReserveAsync(_api.As(owner.Id), room.Id, ApiClient.FutureAt(18), ApiClient.FutureAt(19)));

        var asOwner = await _api.As(owner.Id).GetAsync($"/api/reservations/{created.Id}");
        var asStranger = await _api.As(stranger.Id).GetAsync($"/api/reservations/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, asOwner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, asStranger.StatusCode);
    }
}
