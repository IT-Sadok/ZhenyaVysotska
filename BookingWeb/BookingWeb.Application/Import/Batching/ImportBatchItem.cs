using System.Diagnostics.CodeAnalysis;
using BookingWeb.Application.Common.Results;
using BookingWeb.Application.Import.Parsing;

namespace BookingWeb.Application.Import.Batching;

public sealed record ImportBatchItem
{
    public const int RowsPerHost = 3;

    private ImportBatchItem(int lineNumber, ImportHostDto? host, IReadOnlyList<ImportLineError> errors)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(lineNumber);

        LineNumber = lineNumber;
        Host = host;
        Errors = errors;
    }

    public int LineNumber { get; }
    public ImportHostDto? Host { get; }
    public IReadOnlyList<ImportLineError> Errors { get; }

    [MemberNotNullWhen(true, nameof(Host))]
    public bool HasHost => Host is not null;

    public IReadOnlyList<ImportListingDto> Listings => Host?.Listings ?? [];

    public int RowCount => (HasHost ? RowsPerHost + Listings.Count : 0) + Errors.Count;

    public static ImportBatchItem CreateAccepted(
        int lineNumber,
        ImportHostDto host,
        IReadOnlyList<ImportListingDto> listings,
        IReadOnlyList<ImportLineError> listingErrors)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new ImportBatchItem(lineNumber, host with { Listings = listings }, listingErrors);
    }

    public static ImportBatchItem CreateFailedLine(int lineNumber, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new ImportBatchItem(lineNumber, null, [new ImportLineError(lineNumber, null, null, error)]);
    }

    public static ImportBatchItem CreateRejectedHost(
        int lineNumber,
        ImportHostDto host,
        Error error,
        IReadOnlyList<ImportLineError>? existingErrors = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(error);

        var errors = new List<ImportLineError> { new(lineNumber, host.ExternalId, null, error) };
        errors.AddRange(existingErrors ?? []);
        errors.AddRange((host.Listings ?? []).Select(listing =>
            new ImportLineError(lineNumber, host.ExternalId, listing?.ExternalId, ImportErrors.HostRejected)));

        return new ImportBatchItem(lineNumber, null, errors);
    }
}
