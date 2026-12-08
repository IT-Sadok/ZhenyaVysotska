namespace BookingWeb.Application.Import.Batching;

public sealed class ImportBatch
{
    public ImportBatch(IReadOnlyList<ImportBatchItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfZero(items.Count);

        Items = items;
        HostCount = items.Count(item => item.HasHost);
        RowCount = items.Sum(item => item.RowCount);
    }

    public IReadOnlyList<ImportBatchItem> Items { get; }
    public int HostCount { get; }
    public int RowCount { get; }

    public int LineCount => Items.Count;
    public int FirstLineNumber => Items[0].LineNumber;
    public int LastLineNumber => Items[^1].LineNumber;

    public IEnumerable<ImportLineError> Errors => Items.SelectMany(item => item.Errors);
}
