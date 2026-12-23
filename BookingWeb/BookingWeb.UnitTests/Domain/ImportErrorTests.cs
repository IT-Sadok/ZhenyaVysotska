using BookingWeb.Domain.Entities;
using Shouldly;

namespace BookingWeb.UnitTests.Domain;

public sealed class ImportErrorTests
{
    private static readonly Guid JobId = Guid.NewGuid();
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static ImportError CreateError(
        Guid? importJobId = null,
        int lineNumber = 7,
        string? hostExternalId = "h-1",
        string? listingExternalId = "l-1",
        string code = "Import.InvalidListing",
        string? message = "Price must be positive.")
    {
        return ImportError.Create(
            importJobId ?? JobId, lineNumber, hostExternalId, listingExternalId, code, message, CreatedAt);
    }

    [Fact]
    public void Create_ShouldCreateTrimmedError_WhenArgumentsAreValid()
    {
        var error = CreateError(
            hostExternalId: " h-1 ",
            listingExternalId: " l-1 ",
            code: " Import.InvalidListing ",
            message: " Price must be positive. ");

        error.Id.ShouldNotBe(Guid.Empty);
        error.ImportJobId.ShouldBe(JobId);
        error.LineNumber.ShouldBe(7);
        error.HostExternalId.ShouldBe("h-1");
        error.ListingExternalId.ShouldBe("l-1");
        error.Code.ShouldBe("Import.InvalidListing");
        error.Message.ShouldBe("Price must be positive.");
        error.CreatedAtUtc.ShouldBe(CreatedAt);
    }

    [Fact]
    public void Create_ShouldStoreNulls_WhenLineCouldNotBeParsed()
    {
        var error = CreateError(hostExternalId: null, listingExternalId: "  ", message: "");

        error.HostExternalId.ShouldBeNull();
        error.ListingExternalId.ShouldBeNull();
        error.Message.ShouldBeNull();
    }

    [Fact]
    public void Create_ShouldThrow_WhenJobIdIsEmpty()
    {
        Should.Throw<ArgumentException>(() => CreateError(importJobId: Guid.Empty));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ShouldThrow_WhenLineNumberIsNotPositive(int lineNumber)
    {
        Should.Throw<ArgumentException>(() => CreateError(lineNumber: lineNumber));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenCodeIsBlank(string code)
    {
        Should.Throw<ArgumentException>(() => CreateError(code: code));
    }
}
