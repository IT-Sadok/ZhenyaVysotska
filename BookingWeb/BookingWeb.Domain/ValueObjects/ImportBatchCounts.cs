using Ardalis.GuardClauses;

namespace BookingWeb.Domain.ValueObjects;

/// <summary>
/// What happened in one committed import batch. Every file line is counted exactly once
/// as <see cref="ImportedHosts"/>, <see cref="SkippedHosts"/> or <see cref="FailedLines"/>.
/// </summary>
public sealed record ImportBatchCounts
{
    /// <summary>Lines whose host was created.</summary>
    public int ImportedHosts { get; }

    /// <summary>Lines whose host already existed (found by external id); its new listings may still be imported.</summary>
    public int SkippedHosts { get; }

    /// <summary>Lines rejected as a whole: unparseable JSON, invalid host, duplicate or existing email.</summary>
    public int FailedLines { get; }

    /// <summary>Listings created, for new and for already existing hosts.</summary>
    public int ImportedListings { get; }

    /// <summary>Report entries written: one per failed line and one per rejected listing.</summary>
    public int Errors { get; }

    public int LineCount => ImportedHosts + SkippedHosts + FailedLines;

    public ImportBatchCounts(int importedHosts, int skippedHosts, int failedLines, int importedListings, int errors)
    {
        Guard.Against.Negative(importedHosts);
        Guard.Against.Negative(skippedHosts);
        Guard.Against.Negative(failedLines);
        Guard.Against.Negative(importedListings);
        Guard.Against.Negative(errors);

        ImportedHosts = importedHosts;
        SkippedHosts = skippedHosts;
        FailedLines = failedLines;
        ImportedListings = importedListings;
        Errors = errors;
    }
}
