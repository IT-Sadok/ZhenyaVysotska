using BookingWeb.Application.Import;
using BookingWeb.Application.Import.Parsing;
using BookingWeb.Application.Listings;
using BookingWeb.Domain.ValueObjects;
using Moq;
using Shouldly;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportMapperTests
{
    private const string Source = "acme";

    private static readonly GeoPoint PublicPoint = new(50.452, 30.525);

    private readonly Mock<ILocationObfuscator> _obfuscator = new();

    public ImportMapperTests()
    {
        _obfuscator.Setup(o => o.Obfuscate(It.IsAny<GeoPoint>())).Returns(PublicPoint);
    }

    private static ImportListingDto CreateValidListing() =>
        new("l-1", " Loft ", "Cozy", "Kyiv", "Kyiv", "Khreshchatyk 1", 50.45, 30.52, 120.50m, 2,
            new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void ToUserProfile_ShouldMapNamesAndExternalReference_WhenHostIsValid()
    {
        var userId = Guid.CreateVersion7();
        var host = new ImportHostDto("h-1", "anna@example.com", "Anna", "Shevchenko", []);

        var profile = ImportMapper.ToUserProfile(host, userId, Source);

        profile.UserId.ShouldBe(userId);
        profile.FirstName.ShouldBe("Anna");
        profile.LastName.ShouldBe("Shevchenko");
        profile.ExternalSource.ShouldBe(Source);
        profile.ExternalId.ShouldBe("h-1");
    }

    [Fact]
    public void ToListing_ShouldMapFieldsAndExternalReference_WhenListingIsValid()
    {
        var hostId = Guid.CreateVersion7();

        var listing = ImportMapper.ToListing(CreateValidListing(), hostId, Source, _obfuscator.Object);

        listing.HostId.ShouldBe(hostId);
        listing.Title.ShouldBe("Loft");
        listing.Description.ShouldBe("Cozy");
        listing.Region.ShouldBe("Kyiv");
        listing.City.ShouldBe("Kyiv");
        listing.Address.ShouldBe("Khreshchatyk 1");
        listing.PricePerNight.ShouldBe(120.50m);
        listing.MaxGuests.ShouldBe(2);
        listing.IsActive.ShouldBeTrue();
        listing.CreatedAtUtc.ShouldBe(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));
        listing.ExternalSource.ShouldBe(Source);
        listing.ExternalId.ShouldBe("l-1");
    }

    [Fact]
    public void ToListing_ShouldUseObfuscatedPublicLocation_WhenListingIsValid()
    {
        var listing = ImportMapper.ToListing(CreateValidListing(), Guid.CreateVersion7(), Source, _obfuscator.Object);

        listing.Location.ShouldBe(new GeoPoint(50.45, 30.52));
        listing.PublicLocation.ShouldBe(PublicPoint);
        _obfuscator.Verify(o => o.Obfuscate(new GeoPoint(50.45, 30.52)), Times.Once);
    }

    [Fact]
    public void ToListing_ShouldConvertCreatedAtToUtc_WhenFileHasOffset()
    {
        var dto = CreateValidListing() with
        {
            CreatedAtUtc = new DateTimeOffset(2024, 5, 1, 13, 0, 0, TimeSpan.FromHours(3))
        };

        var listing = ImportMapper.ToListing(dto, Guid.CreateVersion7(), Source, _obfuscator.Object);

        listing.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        listing.CreatedAtUtc.ShouldBe(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));
    }
}
