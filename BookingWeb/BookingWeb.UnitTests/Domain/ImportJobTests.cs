using BookingWeb.Domain.Entities;
using BookingWeb.Domain.ValueObjects;
using Shouldly;

namespace BookingWeb.UnitTests.Domain;

public sealed class ImportJobTests
{
    private const string Hash = "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08";
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StartedAt = CreatedAt.AddMinutes(1);
    private static readonly DateTimeOffset FinishedAt = CreatedAt.AddHours(2);

    private static ImportJob CreateJob(
        string externalSource = "rogy",
        string fileName = "hosts.ndjson",
        string fileHash = Hash,
        long fileSize = 1024)
    {
        return ImportJob.Create(externalSource, fileName, fileHash, fileSize, CreatedAt);
    }

    private static ImportJob CreateRunningJob()
    {
        var job = CreateJob();
        job.Start(StartedAt);
        return job;
    }

    private static ImportBatchCounts Counts(
        int importedHosts = 0, int skippedHosts = 0, int failedLines = 0, int importedListings = 0, int errors = 0)
    {
        return new ImportBatchCounts(importedHosts, skippedHosts, failedLines, importedListings, errors);
    }

    [Fact]
    public void Create_ShouldCreatePendingJobWithZeroProgress_WhenArgumentsAreValid()
    {
        var job = CreateJob(externalSource: "  rogy  ", fileName: "  hosts.ndjson  ");

        job.Id.ShouldNotBe(Guid.Empty);
        job.ExternalSource.ShouldBe("rogy");
        job.FileName.ShouldBe("hosts.ndjson");
        job.FileHash.ShouldBe(Hash);
        job.FileSize.ShouldBe(1024);
        job.Status.ShouldBe(ImportJobStatus.Pending);
        job.Cursor.ShouldBe(0);
        job.ImportedHosts.ShouldBe(0);
        job.SkippedHosts.ShouldBe(0);
        job.FailedLines.ShouldBe(0);
        job.ImportedListings.ShouldBe(0);
        job.ErrorCount.ShouldBe(0);
        job.CreatedAtUtc.ShouldBe(CreatedAt);
        job.StartedAtUtc.ShouldBeNull();
        job.FinishedAtUtc.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenExternalSourceIsBlank(string externalSource)
    {
        Should.Throw<ArgumentException>(() => CreateJob(externalSource: externalSource));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenFileNameIsBlank(string fileName)
    {
        Should.Throw<ArgumentException>(() => CreateJob(fileName: fileName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("9f86d081")]
    [InlineData("9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08")]
    [InlineData("zz86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08")]
    public void Create_ShouldThrow_WhenFileHashIsNotLowercaseSha256Hex(string fileHash)
    {
        Should.Throw<ArgumentException>(() => CreateJob(fileHash: fileHash));
    }

    [Fact]
    public void Create_ShouldThrow_WhenFileSizeIsNegative()
    {
        Should.Throw<ArgumentException>(() => CreateJob(fileSize: -1));
    }

    [Fact]
    public void Start_ShouldSetRunningAndStartTime_WhenJobIsPending()
    {
        var job = CreateJob();

        job.Start(StartedAt);

        job.Status.ShouldBe(ImportJobStatus.Running);
        job.StartedAtUtc.ShouldBe(StartedAt);
    }

    [Fact]
    public void Start_ShouldResumeKeepingProgressAndFirstStartTime_WhenJobFailed()
    {
        var job = CreateRunningJob();
        job.RecordBatchProgress(lastLine: 10, Counts(importedHosts: 10, importedListings: 25));
        job.Fail(FinishedAt);

        job.Start(FinishedAt.AddMinutes(5));

        job.Status.ShouldBe(ImportJobStatus.Running);
        job.Cursor.ShouldBe(10);
        job.ImportedHosts.ShouldBe(10);
        job.ImportedListings.ShouldBe(25);
        job.StartedAtUtc.ShouldBe(StartedAt);
        job.FinishedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void Start_ShouldResume_WhenJobWasCancelled()
    {
        var job = CreateRunningJob();
        job.Cancel(FinishedAt);

        job.Start(FinishedAt.AddMinutes(5));

        job.Status.ShouldBe(ImportJobStatus.Running);
    }

    [Fact]
    public void Start_ShouldThrow_WhenJobIsAlreadyRunning()
    {
        var job = CreateRunningJob();

        Should.Throw<InvalidOperationException>(() => job.Start(StartedAt));
    }

    [Fact]
    public void Start_ShouldThrow_WhenJobIsCompleted()
    {
        var job = CreateRunningJob();
        job.Complete(FinishedAt);

        Should.Throw<InvalidOperationException>(() => job.Start(FinishedAt));
    }

    [Fact]
    public void RecordBatchProgress_ShouldMoveCursorAndAccumulateCounters_WhenBatchesFollowEachOther()
    {
        var job = CreateRunningJob();

        job.RecordBatchProgress(lastLine: 100, Counts(
            importedHosts: 90, skippedHosts: 5, failedLines: 5, importedListings: 300, errors: 8));
        job.RecordBatchProgress(lastLine: 150, Counts(
            importedHosts: 40, skippedHosts: 10, failedLines: 0, importedListings: 120, errors: 1));

        job.Cursor.ShouldBe(150);
        job.ImportedHosts.ShouldBe(130);
        job.SkippedHosts.ShouldBe(15);
        job.FailedLines.ShouldBe(5);
        job.ImportedListings.ShouldBe(420);
        job.ErrorCount.ShouldBe(9);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(50)]
    public void RecordBatchProgress_ShouldThrow_WhenLastLineDoesNotMoveCursorForward(int lastLine)
    {
        var job = CreateRunningJob();
        job.RecordBatchProgress(lastLine: 100, Counts(importedHosts: 100));

        Should.Throw<ArgumentException>(() => job.RecordBatchProgress(lastLine, Counts()));
        job.Cursor.ShouldBe(100);
    }

    [Theory]
    [InlineData(9, 0, 0)]
    [InlineData(10, 1, 0)]
    public void RecordBatchProgress_ShouldThrow_WhenLineCountersDoNotMatchBatchSize(
        int importedHosts, int skippedHosts, int failedLines)
    {
        var job = CreateRunningJob();

        Should.Throw<ArgumentException>(
            () => job.RecordBatchProgress(lastLine: 10, Counts(importedHosts, skippedHosts, failedLines)));
        job.Cursor.ShouldBe(0);
    }

    [Fact]
    public void RecordBatchProgress_ShouldNotCountListingsAsLines_WhenBatchHasListings()
    {
        var job = CreateRunningJob();
        
        job.RecordBatchProgress(lastLine: 3, Counts(importedHosts: 2, skippedHosts: 1, importedListings: 50));

        job.Cursor.ShouldBe(3);
        job.ImportedListings.ShouldBe(50);
    }

    [Fact]
    public void RecordBatchProgress_ShouldThrow_WhenCountsAreNull()
    {
        var job = CreateRunningJob();

        Should.Throw<ArgumentNullException>(() => job.RecordBatchProgress(lastLine: 1, null!));
    }

    [Fact]
    public void RecordBatchProgress_ShouldThrow_WhenJobIsNotRunning()
    {
        var job = CreateJob();

        Should.Throw<InvalidOperationException>(
            () => job.RecordBatchProgress(lastLine: 1, Counts(importedHosts: 1)));
    }

    [Fact]
    public void Complete_ShouldSetCompleted_WhenReportIsEmpty()
    {
        var job = CreateRunningJob();
        job.RecordBatchProgress(lastLine: 5, Counts(importedHosts: 4, skippedHosts: 1));

        job.Complete(FinishedAt);

        job.Status.ShouldBe(ImportJobStatus.Completed);
        job.FinishedAtUtc.ShouldBe(FinishedAt);
    }

    [Fact]
    public void Complete_ShouldSetCompletedWithErrors_WhenOnlyListingErrorsWereReported()
    {
        var job = CreateRunningJob();
        job.RecordBatchProgress(lastLine: 5, Counts(importedHosts: 5, errors: 2));

        job.Complete(FinishedAt);

        job.Status.ShouldBe(ImportJobStatus.CompletedWithErrors);
    }

    [Fact]
    public void Fail_ShouldSetFailedAndFinishTime_WhenJobIsRunning()
    {
        var job = CreateRunningJob();

        job.Fail(FinishedAt);

        job.Status.ShouldBe(ImportJobStatus.Failed);
        job.FinishedAtUtc.ShouldBe(FinishedAt);
    }

    [Fact]
    public void Cancel_ShouldSetCancelledAndFinishTime_WhenJobIsRunning()
    {
        var job = CreateRunningJob();

        job.Cancel(FinishedAt);

        job.Status.ShouldBe(ImportJobStatus.Cancelled);
        job.FinishedAtUtc.ShouldBe(FinishedAt);
    }

    [Fact]
    public void Complete_ShouldThrow_WhenJobIsPending()
    {
        Should.Throw<InvalidOperationException>(() => CreateJob().Complete(FinishedAt));
    }

    [Fact]
    public void Fail_ShouldThrow_WhenJobIsPending()
    {
        Should.Throw<InvalidOperationException>(() => CreateJob().Fail(FinishedAt));
    }

    [Fact]
    public void Cancel_ShouldThrow_WhenJobIsPending()
    {
        Should.Throw<InvalidOperationException>(() => CreateJob().Cancel(FinishedAt));
    }
}
