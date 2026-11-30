using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BookingWeb.Application.Auth.Requests;
using BookingWeb.Application.Auth.Responses;
using BookingWeb.Application.Bookings.Requests;
using BookingWeb.Application.Common;
using BookingWeb.Application.Listings;
using BookingWeb.Application.Listings.Requests;
using BookingWeb.Domain;
using BookingWeb.Domain.Constants;

namespace BookingWeb.IntegrationTests.Infrastructure;

[Collection(ApiCollection.Name)]
public abstract class ApiTestBase : IAsyncLifetime
{
    protected const string DefaultPassword = "Password1!";
    protected const double KyivLatitude = 50.4501;
    protected const double KyivLongitude = 30.5234;

    protected ApiTestBase(ApiFactory factory)
    {
        Factory = factory;
        Client = CreateClient();
    }
    
    protected IPAddress ClientIp { get; } = new(Guid.NewGuid().ToByteArray());

    protected ApiFactory Factory { get; }
    
    protected HttpClient Client { get; }

    public Task InitializeAsync()
    {
        Factory.ResetGeocoding();
        return Factory.ResetDatabaseAsync();
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }
    
    protected async Task<AuthResponse> RegisterAsync(
        string email,
        string role = Roles.Client,
        string firstName = "Ivan",
        string lastName = "Petrenko")
    {
        var request = new RegisterRequest(email, DefaultPassword, firstName, lastName, role);

        var response = await Client.PostAsJsonAsync("/api/auth/register", request);

        await response.ShouldHaveStatusAsync(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    protected async Task<AuthResponse> LoginAsync(string email, string password = DefaultPassword)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

        await response.ShouldHaveStatusAsync(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    protected Task<AuthResponse> LoginAsAdminAsync()
    {
        return LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
    }
    
    // Booking rules use the Kyiv date; UtcNow would be "yesterday" from 21:00/22:00 UTC and make tests flaky.
    protected static DateOnly Today => TimeProvider.System.GetPlatformToday();
    
    protected async Task<HttpClient> CreateUserClientAsync(string email, string role)
    {
        var auth = await RegisterAsync(email, role);
        return CreateAuthorizedClient(auth.AccessToken);
    }

    protected static async Task<HostListingDto> CreateListingAsync(
        HttpClient hostClient,
        decimal pricePerNight = 1000m,
        int maxGuests = 4,
        string city = "Kyiv",
        double latitude = KyivLatitude,
        double longitude = KyivLongitude)
    {
        var request = new ListingRequest(
            "Loft", "Cozy loft", "Kyiv", city, "Khreshchatyk 1", latitude, longitude, pricePerNight, maxGuests);

        var response = await hostClient.PostAsJsonAsync("/api/listings", request);

        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<HostListingDto>())!;
    }
    
    protected static Task<HttpResponseMessage> BookAsync(
        HttpClient clientClient, Guid listingId, DateOnly checkIn, DateOnly checkOut, int guests = 2)
    {
        return clientClient.PostAsJsonAsync(
            "/api/bookings", new CreateBookingRequest(listingId, checkIn, checkOut, guests));
    }
    
    protected HttpClient CreateAuthorizedClient(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    protected HttpClient CreateClient(IPAddress? ip = null)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName, (ip ?? ClientIp).ToString());
        return client;
    }
}