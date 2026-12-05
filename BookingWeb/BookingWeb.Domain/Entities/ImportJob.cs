using Ardalis.GuardClauses;
using BookingWeb.Domain.ValueObjects;

namespace BookingWeb.Domain.Entities;
public sealed class ImportJob
{
    public Guid Id { get; private set; }
    public string ExternalSource { get; private set; } = null!;
    public string FileName { get; private set; } = null!;
    public string FileHash { get; private set; } = null!;
    public long FileSize { get; private set; }
    public ImportJobStatus Status { get; private set; }
    public int Cursor { get; private set; }
    public int ImportedHosts { get; private set; }
    public int SkippedHosts { get; private set; }
    public int FailedLines { get; private set; }
    public int ImportedListings { get; private set; }
    public int ErrorCount { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }

    private ImportJob() { }

    public static ImportJob Create(
        string externalSource,
        string fileName,
        string fileHash,
        long fileSize,
        DateTimeOffset createdAtUtc)
    {
        Guard.Against.NullOrWhiteSpace(externalSource);
        Guard.Against.NullOrWhiteSpace(fileName);
        Guard.Against.InvalidFormat(fileHash, nameof(fileHash), "^[0-9a-f]{64}$",
            "File hash must be a lowercase hex SHA-256 (64 characters).");
        Guard.Against.Negative(fileSize);

        return new ImportJob
        {
            Id = Guid.CreateVersion7(createdAtUtc),
            ExternalSource = externalSource.Trim(),
            FileName = fileName.Trim(),
            FileHash = fileHash,
            FileSize = fileSize,
            Status = ImportJobStatus.Pending,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Start(DateTimeOffset startedAtUtc)
    {
        if (Status is not (ImportJobStatus.Pending or ImportJobStatus.Failed or ImportJobStatus.Cancelled))
        {
            throw new InvalidOperationException($"Cannot start a job with status '{Status}'.");
        }

        Status = ImportJobStatus.Running;
        StartedAtUtc ??= startedAtUtc;
        FinishedAtUtc = null;
    }

    public void RecordBatchProgress(int lastLine, ImportBatchCounts counts)
    {
        Guard.Against.Null(counts);
        Guard.Against.Expression(
            line => line <= Cursor,
            lastLine,
            $"Batch must end after the current cursor ({Cursor}).");
        Guard.Against.Expression(
            lineCount => lineCount != counts.LineCount,
            lastLine - Cursor,
            "Every line of the batch must be counted exactly once as an imported host, a skipped host or a failed line.");

        EnsureRunning();

        Cursor = lastLine;
        ImportedHosts += counts.ImportedHosts;
        SkippedHosts += counts.SkippedHosts;
        FailedLines += counts.FailedLines;
        ImportedListings += counts.ImportedListings;
        ErrorCount += counts.Errors;
    }
    
    public void Complete(DateTimeOffset finishedAtUtc)
    {
        EnsureRunning();

        Status = ErrorCount > 0 ? ImportJobStatus.CompletedWithErrors : ImportJobStatus.Completed;
        FinishedAtUtc = finishedAtUtc;
    }
    
    public void Fail(DateTimeOffset finishedAtUtc)
    {
        EnsureRunning();

        Status = ImportJobStatus.Failed;
        FinishedAtUtc = finishedAtUtc;
    }

    public void Cancel(DateTimeOffset finishedAtUtc)
    {
        EnsureRunning();

        Status = ImportJobStatus.Cancelled;
        FinishedAtUtc = finishedAtUtc;
    }

    private void EnsureRunning()
    {
        if (Status != ImportJobStatus.Running)
        {
            throw new InvalidOperationException($"Job must be running, but its status is '{Status}'.");
        }
    }
}
