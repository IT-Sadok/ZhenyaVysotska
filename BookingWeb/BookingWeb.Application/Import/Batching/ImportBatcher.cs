using System.Runtime.CompilerServices;
using BookingWeb.Application.Common.Settings;
using BookingWeb.Application.Import.Parsing;
using Microsoft.Extensions.Options;

namespace BookingWeb.Application.Import.Batching;

public sealed class ImportBatcher
{
    private readonly ImportLineClassifier _classifier;
    private readonly ImportBatchSettings _settings;

    public ImportBatcher(ImportLineClassifier classifier, IOptions<ImportBatchSettings> settings)
    {
        _classifier = classifier;
        _settings = settings.Value;

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_settings.MaxHostsPerBatch);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_settings.MaxRowsPerBatch);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_settings.MaxLinesPerBatch);
    }

    public async IAsyncEnumerable<ImportBatch> BatchAsync(
        IAsyncEnumerable<ParsedLine> lines,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var deduplicator = new ImportBatchDeduplicator();
        var items = new List<ImportBatchItem>();
        var hosts = 0;
        var rows = 0;

        await foreach (var line in lines.WithCancellation(cancellationToken))
        {
            var item = _classifier.Classify(line);

            if (items.Count > 0 && rows + item.RowCount > _settings.MaxRowsPerBatch)
            {
                yield return Flush();
            }

            item = deduplicator.Apply(item);
            items.Add(item);
            rows += item.RowCount;
            if (item.HasHost)
            {
                hosts++;
            }

            if (hosts >= _settings.MaxHostsPerBatch
                || items.Count >= _settings.MaxLinesPerBatch
                || rows >= _settings.MaxRowsPerBatch)
            {
                yield return Flush();
            }
        }

        if (items.Count > 0)
        {
            yield return Flush();
        }

        ImportBatch Flush()
        {
            var batch = new ImportBatch(items);
            items = [];
            hosts = 0;
            rows = 0;
            deduplicator.Reset();
            return batch;
        }
    }
}
