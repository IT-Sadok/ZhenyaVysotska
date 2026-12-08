using System.Runtime.CompilerServices;
using BookingWeb.Application.Import;
using BookingWeb.Application.Import.Batching;
using BookingWeb.Application.Import.Parsing;
using BookingWeb.Application.Import.Validators;
using BookingWeb.UnitTests.TestDoubles;

namespace BookingWeb.UnitTests.Import;

internal static class ImportTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    public static ImportLineClassifier CreateClassifier() =>
        new(new ImportHostValidator(), new ImportListingValidator(new FixedTimeProvider(Now)));

    public static ImportListingDto Listing(string externalId) =>
        new(externalId, "Loft", "Cozy", "Kyiv", "Kyiv", "Khreshchatyk 1", 50.45, 30.52, 120.50m, 2,
            new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));

    public static ImportListingDto InvalidListing(string externalId) =>
        Listing(externalId) with { Title = "", PricePerNight = 0m };

    public static ImportHostDto Host(string externalId, string? email = null, params ImportListingDto[] listings) =>
        new(externalId, email ?? $"{externalId}@example.com", "Olena", "Koval", listings);

    public static ImportHostDto HostWithListings(string externalId, int listingCount) =>
        Host(externalId, null, Enumerable.Range(1, listingCount)
            .Select(i => Listing($"{externalId}-l{i}"))
            .ToArray());

    public static ParsedLine Line(int lineNumber, ImportHostDto host) => ParsedLine.Success(lineNumber, host);

    public static ParsedLine BrokenLine(int lineNumber) => ParsedLine.Failure(lineNumber, ImportErrors.InvalidJson);

    public static ImportBatchItem Accepted(int lineNumber, ImportHostDto host) =>
        CreateClassifier().Classify(Line(lineNumber, host));

    public static IEnumerable<ParsedLine> Lines(params ImportHostDto[] hosts) =>
        hosts.Select((host, index) => Line(index + 1, host));

    public static async IAsyncEnumerable<ParsedLine> ToAsync(
        IEnumerable<ParsedLine> lines,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return line;
        }
    }
}
