using BookingWeb.Domain.Entities;
using BookingWeb.Domain.ValueObjects;
using BookingWeb.Infrastructure.Persistence;
using BookingWeb.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace BookingWeb.IntegrationTests.Persistence;

public sealed class ImportJobPersistenceTests : ApiTestBase
{
    private const string Hash = "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08";
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public ImportJobPersistenceTests(ApiFactory factory) : base(factory)
    {
        
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldPersistJobStateAndProgress_WhenJobIsRunning()
    {
        var job = ImportJob.Create("rogy", "hosts.ndjson", Hash, 1024, CreatedAt);
        job.Start(CreatedAt.AddMinutes(1));
        job.RecordBatchProgress(lastLine: 10, new ImportBatchCounts(
            importedHosts: 7, skippedHosts: 2, failedLines: 1, importedListings: 20, errors: 3));
        await SaveAsync(job);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var saved = await db.ImportJobs.AsNoTracking().SingleAsync(j => j.Id == job.Id);

        saved.ExternalSource.ShouldBe("rogy");
        saved.FileName.ShouldBe("hosts.ndjson");
        saved.FileHash.ShouldBe(Hash);
        saved.FileSize.ShouldBe(1024);
        saved.Status.ShouldBe(ImportJobStatus.Running);
        saved.Cursor.ShouldBe(10);
        saved.ImportedHosts.ShouldBe(7);
        saved.SkippedHosts.ShouldBe(2);
        saved.FailedLines.ShouldBe(1);
        saved.ImportedListings.ShouldBe(20);
        saved.ErrorCount.ShouldBe(3);
        saved.StartedAtUtc.ShouldBe(CreatedAt.AddMinutes(1));
        saved.FinishedAtUtc.ShouldBeNull();

        var storedStatus = await db.Database
            .SqlQuery<string>($"""SELECT "Status" AS "Value" FROM "ImportJobs" WHERE "Id" = {job.Id}""")
            .SingleAsync();
        storedStatus.ShouldBe(nameof(ImportJobStatus.Running));
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldPersistErrorWithLongExternalIds_WhenIdsExceedEntityLimits()
    {
        var job = ImportJob.Create("rogy", "hosts.ndjson", Hash, 1024, CreatedAt);
        var tooLongId = new string('x', 500);
        var error = ImportError.Create(
            job.Id, 3, tooLongId, tooLongId, "Import.InvalidHost", "ExternalId is too long.", CreatedAt);
        await SaveAsync(job, error);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var saved = await db.ImportErrors.AsNoTracking().SingleAsync(e => e.Id == error.Id);

        saved.ImportJobId.ShouldBe(job.Id);
        saved.LineNumber.ShouldBe(3);
        saved.HostExternalId.ShouldBe(tooLongId);
        saved.ListingExternalId.ShouldBe(tooLongId);
        saved.Code.ShouldBe("Import.InvalidHost");
        saved.Message.ShouldBe("ExternalId is too long.");
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldThrowForeignKeyViolation_WhenJobDoesNotExist()
    {
        var error = ImportError.Create(
            Guid.NewGuid(), 1, null, null, "Import.InvalidJson", null, CreatedAt);

        var exception = await Should.ThrowAsync<DbUpdateException>(() => SaveAsync(error));

        var pgException = exception.InnerException.ShouldBeOfType<PostgresException>();
        pgException.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    [Fact]
    public async Task DeleteJob_ShouldDeleteItsErrors_WhenJobIsDeleted()
    {
        var job = ImportJob.Create("rogy", "hosts.ndjson", Hash, 1024, CreatedAt);
        var otherJob = ImportJob.Create("rogy", "other.ndjson", Hash, 2048, CreatedAt);
        await SaveAsync(
            job,
            otherJob,
            ImportError.Create(job.Id, 1, null, null, "Import.InvalidJson", null, CreatedAt),
            ImportError.Create(job.Id, 2, "h-2", null, "Import.InvalidHost", null, CreatedAt),
            ImportError.Create(otherJob.Id, 1, null, null, "Import.InvalidJson", null, CreatedAt));

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.ImportJobs.Where(j => j.Id == job.Id).ExecuteDeleteAsync();

        var remaining = await db.ImportErrors.AsNoTracking().Select(e => e.ImportJobId).ToListAsync();
        remaining.ShouldBe([otherJob.Id]);
    }

    private async Task SaveAsync(params object[] entities)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
