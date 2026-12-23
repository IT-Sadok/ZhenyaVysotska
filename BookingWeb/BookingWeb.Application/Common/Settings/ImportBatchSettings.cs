namespace BookingWeb.Application.Common.Settings;

public sealed class ImportBatchSettings
{
    public const string SectionName = "Import:Batching";

    public int MaxHostsPerBatch { get; init; } = 1000;
    public int MaxRowsPerBatch { get; init; } = 5000;
    public int MaxLinesPerBatch { get; init; } = 2000;
}
