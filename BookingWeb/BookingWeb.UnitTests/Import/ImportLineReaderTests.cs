using System.Text;
using BookingWeb.Application.Import;
using BookingWeb.Application.Import.Parsing;
using Shouldly;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportLineReaderTests
{
    private const string FullHostLine =
        """{"externalId":"h-1","email":"anna@example.com","firstName":"Anna","lastName":"Shevchenko","listings":[{"externalId":"l-1","title":"Loft","description":"Cozy","region":"Kyiv","city":"Kyiv","address":"Khreshchatyk 1","latitude":50.45,"longitude":30.52,"pricePerNight":120.5,"maxGuests":2,"createdAtUtc":"2024-05-01T10:00:00Z"}]}""";

    private readonly ImportLineReader _reader = new();

    private static string HostLine(string externalId) =>
        $$"""{"externalId":"{{externalId}}","email":"{{externalId}}@example.com","firstName":"Anna","lastName":"Shevchenko","listings":[]}""";

    private static MemoryStream ToStream(string content, bool withBom = false)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new MemoryStream(withBom ? [.. Encoding.UTF8.Preamble, .. bytes] : bytes);
    }

    private async Task<List<ParsedLine>> ReadAllAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var lines = new List<ParsedLine>();
        await foreach (var line in _reader.ReadAsync(stream, cancellationToken))
        {
            lines.Add(line);
        }

        return lines;
    }

    [Fact]
    public async Task ReadAsync_ShouldParseHostWithListings_WhenLineIsValid()
    {
        var lines = await ReadAllAsync(ToStream(FullHostLine));

        var line = lines.ShouldHaveSingleItem();
        line.LineNumber.ShouldBe(1);
        line.IsSuccess.ShouldBeTrue();
        line.Error.ShouldBeNull();
        line.Host.ExternalId.ShouldBe("h-1");
        line.Host.Email.ShouldBe("anna@example.com");
        line.Host.FirstName.ShouldBe("Anna");
        line.Host.LastName.ShouldBe("Shevchenko");

        var listing = line.Host.Listings.ShouldNotBeNull().ShouldHaveSingleItem();
        listing.ExternalId.ShouldBe("l-1");
        listing.Title.ShouldBe("Loft");
        listing.Description.ShouldBe("Cozy");
        listing.Region.ShouldBe("Kyiv");
        listing.City.ShouldBe("Kyiv");
        listing.Address.ShouldBe("Khreshchatyk 1");
        listing.Latitude.ShouldBe(50.45);
        listing.Longitude.ShouldBe(30.52);
        listing.PricePerNight.ShouldBe(120.5m);
        listing.MaxGuests.ShouldBe(2);
        listing.CreatedAtUtc.ShouldBe(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task ReadAsync_ShouldNumberLinesFromOne_WhenFileHasSeveralLines()
    {
        var content = string.Join('\n', HostLine("h-1"), HostLine("h-2"), HostLine("h-3"));

        var lines = await ReadAllAsync(ToStream(content));

        lines.Select(l => l.LineNumber).ShouldBe([1, 2, 3]);
        lines.Select(l => l.Host!.ExternalId).ShouldBe(["h-1", "h-2", "h-3"]);
    }

    [Fact]
    public async Task ReadAsync_ShouldReportInvalidJsonAndContinue_WhenLineIsMalformed()
    {
        var content = string.Join('\n', HostLine("h-1"), """{"externalId":"h-2",""", HostLine("h-3"));

        var lines = await ReadAllAsync(ToStream(content));

        lines.Count.ShouldBe(3);
        lines[0].IsSuccess.ShouldBeTrue();
        lines[1].IsSuccess.ShouldBeFalse();
        lines[1].LineNumber.ShouldBe(2);
        lines[1].Host.ShouldBeNull();
        lines[1].Error.ShouldNotBeNull().Code.ShouldBe(ImportErrors.InvalidJson.Code);
        lines[2].IsSuccess.ShouldBeTrue();
        lines[2].LineNumber.ShouldBe(3);
    }

    [Theory]
    [InlineData("""{"externalId":"h-1","listings":[{"maxGuests":"many"}]}""")]
    [InlineData("""{"externalId":"h-1","listings":42}""")]
    [InlineData("""{"externalId":"h-1","listings":[{"createdAtUtc":"yesterday"}]}""")]
    public async Task ReadAsync_ShouldReportInvalidJson_WhenFieldHasWrongType(string line)
    {
        var lines = await ReadAllAsync(ToStream(line));

        lines.ShouldHaveSingleItem().Error.ShouldNotBeNull().Code.ShouldBe(ImportErrors.InvalidJson.Code);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[1,2]")]
    [InlineData("42")]
    [InlineData("\"host\"")]
    [InlineData("not json at all")]
    public async Task ReadAsync_ShouldReportInvalidJson_WhenLineIsNotHostObject(string line)
    {
        var lines = await ReadAllAsync(ToStream(line));

        var parsed = lines.ShouldHaveSingleItem();
        parsed.LineNumber.ShouldBe(1);
        parsed.Error.ShouldNotBeNull().Code.ShouldBe(ImportErrors.InvalidJson.Code);
    }

    [Fact]
    public async Task ReadAsync_ShouldLeaveMissingFieldsNull_WhenFieldsAreAbsent()
    {
        var lines = await ReadAllAsync(ToStream("""{"externalId":"h-1"}"""));

        var line = lines.ShouldHaveSingleItem();
        line.IsSuccess.ShouldBeTrue();
        line.Host.ExternalId.ShouldBe("h-1");
        line.Host.Email.ShouldBeNull();
        line.Host.FirstName.ShouldBeNull();
        line.Host.Listings.ShouldBeNull();
    }

    [Fact]
    public async Task ReadAsync_ShouldSkipBlankLinesButCountThem_WhenFileHasBlankLines()
    {
        var content = string.Join('\n', HostLine("h-1"), "", "   ", HostLine("h-4"));

        var lines = await ReadAllAsync(ToStream(content));

        lines.Select(l => l.LineNumber).ShouldBe([1, 4]);
        lines.ShouldAllBe(l => l.IsSuccess);
    }

    [Fact]
    public async Task ReadAsync_ShouldNotReturnExtraLine_WhenFileEndsWithNewline()
    {
        var lines = await ReadAllAsync(ToStream(HostLine("h-1") + "\n"));

        lines.ShouldHaveSingleItem().LineNumber.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsync_ShouldParseAllLines_WhenFileUsesWindowsLineEndings()
    {
        var content = HostLine("h-1") + "\r\n" + HostLine("h-2") + "\r\n";

        var lines = await ReadAllAsync(ToStream(content));

        lines.Select(l => l.LineNumber).ShouldBe([1, 2]);
        lines.ShouldAllBe(l => l.IsSuccess);
    }

    [Fact]
    public async Task ReadAsync_ShouldParseFirstLine_WhenFileStartsWithUtf8Bom()
    {
        var lines = await ReadAllAsync(ToStream(HostLine("h-1"), withBom: true));

        var line = lines.ShouldHaveSingleItem();
        line.IsSuccess.ShouldBeTrue();
        line.Host.ExternalId.ShouldBe("h-1");
    }

    [Fact]
    public async Task ReadAsync_ShouldReturnNoLines_WhenFileIsEmpty()
    {
        var lines = await ReadAllAsync(ToStream(""));

        lines.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadAsync_ShouldLeaveStreamOpen_WhenReadingIsFinished()
    {
        var stream = ToStream(HostLine("h-1"));

        await ReadAllAsync(stream);

        stream.CanRead.ShouldBeTrue();
    }

    [Fact]
    public async Task ReadAsync_ShouldThrowOperationCanceled_WhenTokenIsCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(
            () => ReadAllAsync(ToStream(HostLine("h-1")), cts.Token));
    }
}
