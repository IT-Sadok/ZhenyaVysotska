using BookingWeb.Application.Common.Settings;
using BookingWeb.Application.Import;
using BookingWeb.Application.Import.Batching;
using BookingWeb.Application.Import.Parsing;
using Microsoft.Extensions.Options;
using Shouldly;
using static BookingWeb.UnitTests.Import.ImportTestData;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportBatcherTests
{
    private static ImportBatcher CreateBatcher(int maxHosts = 1000, int maxRows = 5000, int maxLines = 2000) =>
        new(CreateClassifier(), Options.Create(new ImportBatchSettings
        {
            MaxHostsPerBatch = maxHosts,
            MaxRowsPerBatch = maxRows,
            MaxLinesPerBatch = maxLines
        }));

    private static Task<List<ImportBatch>> BatchAsync(ImportBatcher batcher, IEnumerable<ParsedLine> lines) =>
        batcher.BatchAsync(ToAsync(lines)).ToListAsync().AsTask();

    private static int[][] LineNumbers(IEnumerable<ImportBatch> batches) =>
        batches.Select(b => b.Items.Select(i => i.LineNumber).ToArray()).ToArray();

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(-1, 1, 1)]
    public void Ctor_ShouldThrow_WhenAnyLimitIsNotPositive(int maxHosts, int maxRows, int maxLines)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => CreateBatcher(maxHosts, maxRows, maxLines));
    }

    [Fact]
    public async Task BatchAsync_ShouldYieldNothing_WhenInputIsEmpty()
    {
        var batches = await BatchAsync(CreateBatcher(), []);

        batches.ShouldBeEmpty();
    }

    [Fact]
    public async Task BatchAsync_ShouldYieldOneBatch_WhenNoLimitIsReached()
    {
        var batches = await BatchAsync(CreateBatcher(), Lines(Host("h-1"), Host("h-2"), Host("h-3")));

        var batch = batches.ShouldHaveSingleItem();
        batch.HostCount.ShouldBe(3);
        batch.LastLineNumber.ShouldBe(3);
    }

    [Fact]
    public async Task BatchAsync_ShouldCloseBatch_WhenMaxHostsIsReached()
    {
        var hosts = Enumerable.Range(1, 5).Select(i => Host($"h-{i}")).ToArray();

        var batches = await BatchAsync(CreateBatcher(maxHosts: 2), Lines(hosts));

        LineNumbers(batches).ShouldBe([[1, 2], [3, 4], [5]]);
    }

    [Fact]
    public async Task BatchAsync_ShouldKeepEveryHost_WhenHostCountIsNotMultipleOfBatchSize()
    {
        var hosts = Enumerable.Range(1, 2350).Select(i => Host($"h-{i}")).ToArray();

        var batches = await BatchAsync(CreateBatcher(maxHosts: 1000), Lines(hosts));

        batches.Select(b => b.HostCount).ShouldBe([1000, 1000, 350]);
        batches.Sum(b => b.HostCount).ShouldBe(2350);
    }

    [Fact]
    public async Task BatchAsync_ShouldNotCountRejectedHosts_WhenCheckingMaxHosts()
    {
        var lines = Lines(Host("h-1"), Host("h-2") with { Email = "" }, Host("h-3"), Host("h-4"));

        var batches = await BatchAsync(CreateBatcher(maxHosts: 2), lines);

        LineNumbers(batches).ShouldBe([[1, 2, 3], [4]]);
    }

    [Fact]
    public async Task BatchAsync_ShouldCloseBatch_WhenMaxLinesIsReachedByBrokenLines()
    {
        var lines = Enumerable.Range(1, 7).Select(BrokenLine);

        var batches = await BatchAsync(CreateBatcher(maxLines: 3), lines);

        LineNumbers(batches).ShouldBe([[1, 2, 3], [4, 5, 6], [7]]);
        batches.ShouldAllBe(b => b.HostCount == 0);
        batches.SelectMany(b => b.Errors).Count().ShouldBe(7);
    }

    [Fact]
    public async Task BatchAsync_ShouldCloseBatch_WhenMaxRowsIsReachedExactly()
    {
        var lines = Lines(HostWithListings("h-1", 2), HostWithListings("h-2", 2), Host("h-3"));

        var batches = await BatchAsync(CreateBatcher(maxRows: 10), lines);

        LineNumbers(batches).ShouldBe([[1, 2], [3]]);
        batches[0].RowCount.ShouldBe(10);
    }

    [Fact]
    public async Task BatchAsync_ShouldStartNewBatch_WhenNextHostDoesNotFit()
    {
        var lines = Lines(HostWithListings("h-1", 2), HostWithListings("h-2", 4), Host("h-3"));

        var batches = await BatchAsync(CreateBatcher(maxRows: 10), lines);

        LineNumbers(batches).ShouldBe([[1], [2, 3]]);
        batches.ShouldAllBe(b => b.RowCount <= 10);
    }

    [Fact]
    public async Task BatchAsync_ShouldPutOversizedHostIntoOwnBatch_WhenHostExceedsMaxRows()
    {
        var lines = Lines(Host("h-1"), HostWithListings("big", 20), Host("h-3"));

        var batches = await BatchAsync(CreateBatcher(maxRows: 10), lines);

        LineNumbers(batches).ShouldBe([[1], [2], [3]]);
        batches[1].Items.ShouldHaveSingleItem().Listings.Count.ShouldBe(20);
    }

    [Fact]
    public async Task BatchAsync_ShouldPutOversizedHostIntoOwnBatch_WhenItIsTheFirstLine()
    {
        var lines = Lines(HostWithListings("big", 20), Host("h-2"));

        var batches = await BatchAsync(CreateBatcher(maxRows: 10), lines);

        LineNumbers(batches).ShouldBe([[1], [2]]);
    }

    [Fact]
    public async Task BatchAsync_ShouldCountErrorRows_WhenCheckingMaxRows()
    {
        var lines = Enumerable.Range(1, 5).Select(BrokenLine);

        var batches = await BatchAsync(CreateBatcher(maxRows: 2), lines);

        LineNumbers(batches).ShouldBe([[1, 2], [3, 4], [5]]);
    }

    [Fact]
    public async Task BatchAsync_ShouldKeepHostWithoutListings_WhenHostHasNoListings()
    {
        var batches = await BatchAsync(CreateBatcher(), Lines(Host("h-1")));

        var item = batches.ShouldHaveSingleItem().Items.ShouldHaveSingleItem();
        item.HasHost.ShouldBeTrue();
        item.Listings.ShouldBeEmpty();
    }

    [Fact]
    public async Task BatchAsync_ShouldKeepLineOrderAndGaps_WhenBlankLinesWereSkipped()
    {
        ParsedLine[] lines = [Line(1, Host("h-1")), BrokenLine(4), Line(6, Host("h-2"))];

        var batches = await BatchAsync(CreateBatcher(), lines);

        var batch = batches.ShouldHaveSingleItem();
        batch.Items.Select(i => i.LineNumber).ShouldBe([1, 4, 6]);
        batch.LastLineNumber.ShouldBe(6);
    }

    [Fact]
    public async Task BatchAsync_ShouldRejectDuplicateEmail_WhenDuplicatesAreInSameBatch()
    {
        var lines = Lines(Host("h-1", "a@example.com"), Host("h-2", "a@example.com"));

        var batches = await BatchAsync(CreateBatcher(), lines);

        var items = batches.ShouldHaveSingleItem().Items;
        items[0].HasHost.ShouldBeTrue();
        items[1].HasHost.ShouldBeFalse();
        items[1].Errors.ShouldHaveSingleItem().Error.ShouldBe(ImportErrors.DuplicateEmailInFile);
    }

    [Fact]
    public async Task BatchAsync_ShouldNotRejectDuplicate_WhenDuplicatesAreInDifferentBatches()
    {
        var lines = Lines(Host("h-1", "a@example.com"), Host("h-1", "a@example.com"));

        var batches = await BatchAsync(CreateBatcher(maxHosts: 1), lines);

        batches.Count.ShouldBe(2);
        batches.ShouldAllBe(b => b.HostCount == 1);
    }

    [Fact]
    public async Task BatchAsync_ShouldDeduplicateAgainstNewBatch_WhenHostDidNotFitIntoPreviousOne()
    {
        var lines = Lines(
            Host("h-1", "a@example.com", Listing("l-1"), Listing("l-2")),
            Host("h-2", "a@example.com", Listing("l-1"), Listing("l-3"), Listing("l-4"), Listing("l-5")));

        var batches = await BatchAsync(CreateBatcher(maxRows: 10), lines);

        LineNumbers(batches).ShouldBe([[1], [2]]);
        var second = batches[1].Items.ShouldHaveSingleItem();
        second.HasHost.ShouldBeTrue();
        second.Listings.Count.ShouldBe(4);
        second.Errors.ShouldBeEmpty();
    }

    [Fact]
    public async Task BatchAsync_ShouldThrow_WhenCancelled()
    {
        using var cts = new CancellationTokenSource();
        var hosts = Enumerable.Range(1, 5).Select(i => Host($"h-{i}")).ToArray();
        var batcher = CreateBatcher(maxHosts: 1);

        await Should.ThrowAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in batcher.BatchAsync(ToAsync(Lines(hosts)), cts.Token))
            {
                await cts.CancelAsync();
            }
        });
    }
}
