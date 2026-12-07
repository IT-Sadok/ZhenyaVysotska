using BookingWeb.Application.Import.Parsing;
using BookingWeb.Application.Import.Validators;
using BookingWeb.UnitTests.TestDoubles;
using FluentValidation.TestHelper;
using Shouldly;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportListingValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly ImportListingValidator _validator = new(new FixedTimeProvider(Now));

    private static ImportListingDto CreateValidListing() =>
        new("l-1", "Loft", "Cozy", "Kyiv", "Kyiv", "Khreshchatyk 1", 50.45, 30.52, 120.50m, 2,
            new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Validate_ShouldPass_WhenListingIsValid()
    {
        _validator.TestValidate(CreateValidListing()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ShouldPass_WhenOptionalFieldsAreMissing()
    {
        var listing = CreateValidListing() with { Description = null, Region = null };

        _validator.TestValidate(listing).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Validate_ShouldFail_WhenExternalIdIsBlank(string? externalId)
    {
        var listing = CreateValidListing() with { ExternalId = externalId };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.ExternalId);
    }

    [Fact]
    public void Validate_ShouldFail_WhenExternalIdIsTooLong()
    {
        var listing = CreateValidListing() with { ExternalId = new string('x', 101) };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.ExternalId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Validate_ShouldFail_WhenRequiredTextIsBlank(string? value)
    {
        var listing = CreateValidListing() with { Title = value, City = value, Address = value };

        var result = _validator.TestValidate(listing);

        result.ShouldHaveValidationErrorFor(x => x.Title);
        result.ShouldHaveValidationErrorFor(x => x.City);
        result.ShouldHaveValidationErrorFor(x => x.Address);
    }

    [Fact]
    public void Validate_ShouldFail_WhenTextExceedsColumnLength()
    {
        var listing = CreateValidListing() with
        {
            Title = new string('t', 201),
            Description = new string('d', 2001),
            Region = new string('r', 101),
            City = new string('c', 101),
            Address = new string('a', 301)
        };

        var result = _validator.TestValidate(listing);

        result.ShouldHaveValidationErrorFor(x => x.Title);
        result.ShouldHaveValidationErrorFor(x => x.Description);
        result.ShouldHaveValidationErrorFor(x => x.Region);
        result.ShouldHaveValidationErrorFor(x => x.City);
        result.ShouldHaveValidationErrorFor(x => x.Address);
    }

    [Fact]
    public void Validate_ShouldFail_WhenCoordinatesAreMissing()
    {
        var listing = CreateValidListing() with { Latitude = null, Longitude = null };

        var result = _validator.TestValidate(listing);

        result.ShouldHaveValidationErrorFor(x => x.Latitude);
        result.ShouldHaveValidationErrorFor(x => x.Longitude);
    }

    [Theory]
    [InlineData(90.0001, 0)]
    [InlineData(-90.0001, 0)]
    [InlineData(0, 180.0001)]
    [InlineData(0, -180.0001)]
    [InlineData(double.NaN, double.NaN)]
    public void Validate_ShouldFail_WhenCoordinatesAreOutOfRange(double latitude, double longitude)
    {
        var listing = CreateValidListing() with { Latitude = latitude, Longitude = longitude };

        _validator.TestValidate(listing).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(90, 180)]
    [InlineData(-90, -180)]
    [InlineData(40.7128, -74.006)]
    public void Validate_ShouldPass_WhenCoordinatesAreWithinWorldRange(double latitude, double longitude)
    {
        var listing = CreateValidListing() with { Latitude = latitude, Longitude = longitude };

        _validator.TestValidate(listing).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-10)]
    public void Validate_ShouldFail_WhenPriceIsMissingOrNotPositive(int? price)
    {
        var listing = CreateValidListing() with { PricePerNight = price };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.PricePerNight);
    }

    [Fact]
    public void Validate_ShouldFail_WhenPriceHasMoreThanTwoDecimals()
    {
        var listing = CreateValidListing() with { PricePerNight = 10.555m };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.PricePerNight);
    }

    [Fact]
    public void Validate_ShouldFail_WhenPriceExceeds18DigitsPrecision()
    {
        var listing = CreateValidListing() with { PricePerNight = 70_000_000_000_000_000.44m };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.PricePerNight);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(51)]
    public void Validate_ShouldFail_WhenMaxGuestsIsMissingOrOutOfRange(int? maxGuests)
    {
        var listing = CreateValidListing() with { MaxGuests = maxGuests };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.MaxGuests);
    }

    [Fact]
    public void Validate_ShouldFail_WhenCreatedAtIsMissing()
    {
        var listing = CreateValidListing() with { CreatedAtUtc = null };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.CreatedAtUtc);
    }

    [Fact]
    public void Validate_ShouldFail_WhenCreatedAtIsInFuture()
    {
        var listing = CreateValidListing() with { CreatedAtUtc = Now.AddSeconds(1) };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.CreatedAtUtc);
    }

    [Fact]
    public void Validate_ShouldPass_WhenCreatedAtIsExactlyNow()
    {
        var listing = CreateValidListing() with { CreatedAtUtc = Now };

        _validator.TestValidate(listing).ShouldNotHaveValidationErrorFor(x => x.CreatedAtUtc);
    }

    [Fact]
    public void Validate_ShouldFail_WhenCreatedAtIsInFutureOnlyInUtc()
    {
        var listing = CreateValidListing() with
        {
            CreatedAtUtc = new DateTimeOffset(2026, 12, 5, 14, 30, 0, TimeSpan.FromHours(2))
        };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.CreatedAtUtc);
    }

    [Fact]
    public void Validate_ShouldFail_WhenCreatedAtIsBeforeUnixEpoch()
    {
        var listing = CreateValidListing() with { CreatedAtUtc = DateTimeOffset.UnixEpoch.AddMilliseconds(-1) };

        _validator.TestValidate(listing).ShouldHaveValidationErrorFor(x => x.CreatedAtUtc);
    }
}
