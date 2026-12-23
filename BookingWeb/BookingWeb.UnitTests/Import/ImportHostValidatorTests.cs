using BookingWeb.Application.Import.Parsing;
using BookingWeb.Application.Import.Validators;
using FluentValidation.TestHelper;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportHostValidatorTests
{
    private readonly ImportHostValidator _validator = new();

    private static ImportHostDto CreateValidHost() =>
        new("h-1", "anna@example.com", "Anna", "Shevchenko", []);

    [Fact]
    public void Validate_ShouldPass_WhenHostIsValid()
    {
        _validator.TestValidate(CreateValidHost()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ShouldPass_WhenListingsAreMissing()
    {
        var host = CreateValidHost() with { Listings = null };

        _validator.TestValidate(host).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ShouldPass_WhenListingIsInvalid()
    {
        var invalidListing = new ImportListingDto(null, null, null, null, null, null, null, null, null, null, null);
        var host = CreateValidHost() with { Listings = [invalidListing] };

        _validator.TestValidate(host).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ShouldFail_WhenExternalIdIsBlank(string? externalId)
    {
        var host = CreateValidHost() with { ExternalId = externalId };

        _validator.TestValidate(host).ShouldHaveValidationErrorFor(x => x.ExternalId);
    }

    [Fact]
    public void Validate_ShouldFail_WhenExternalIdIsTooLong()
    {
        var host = CreateValidHost() with { ExternalId = new string('x', 101) };

        _validator.TestValidate(host).ShouldHaveValidationErrorFor(x => x.ExternalId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Validate_ShouldFail_WhenEmailIsMissingOrMalformed(string? email)
    {
        var host = CreateValidHost() with { Email = email };

        _validator.TestValidate(host).ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Validate_ShouldFail_WhenEmailIsTooLong()
    {
        var host = CreateValidHost() with { Email = new string('a', 245) + "@example.com" };

        _validator.TestValidate(host).ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Validate_ShouldFail_WhenFirstNameIsBlank(string? firstName)
    {
        var host = CreateValidHost() with { FirstName = firstName };

        _validator.TestValidate(host).ShouldHaveValidationErrorFor(x => x.FirstName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Validate_ShouldFail_WhenLastNameIsBlank(string? lastName)
    {
        var host = CreateValidHost() with { LastName = lastName };

        _validator.TestValidate(host).ShouldHaveValidationErrorFor(x => x.LastName);
    }

    [Fact]
    public void Validate_ShouldFail_WhenNamesAreTooLong()
    {
        var host = CreateValidHost() with { FirstName = new string('a', 129), LastName = new string('b', 129) };

        var result = _validator.TestValidate(host);

        result.ShouldHaveValidationErrorFor(x => x.FirstName);
        result.ShouldHaveValidationErrorFor(x => x.LastName);
    }
}
