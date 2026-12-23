using BookingWeb.Domain.ValueObjects;
using Shouldly;

namespace BookingWeb.UnitTests.Domain;

public sealed class ImportBatchCountsTests
{
    [Fact]
    public void Ctor_ShouldSucceed_WhenAllCountsAreZero()
    {
        var counts = new ImportBatchCounts(0, 0, 0, 0, 0);
        
        counts.ImportedHosts.ShouldBe(0);
        counts.SkippedHosts.ShouldBe(0);
        counts.FailedLines.ShouldBe(0);
        counts.ImportedListings.ShouldBe(0);
        counts.Errors.ShouldBe(0);
        counts.LineCount.ShouldBe(0);
    }
    
    [Fact]
    public void Ctor_ShouldKeepAllCounters_WhenCountersAreNotNegative()
    {
        var counts = new ImportBatchCounts(
            importedHosts: 10,
            skippedHosts: 20,
            failedLines: 30,
            importedListings: 4,
            errors: 5);
        
        counts.ImportedHosts.ShouldBe(10);
        counts.SkippedHosts.ShouldBe(20);
        counts.FailedLines.ShouldBe(30);
        counts.ImportedListings.ShouldBe(4);
        counts.Errors.ShouldBe(5);
    }
    
    [Fact]
    public void LineCount_ShouldSumOnlyLineCounters_WhenListingsAndErrorsAreNonZero()
    {
        var counts = new ImportBatchCounts(
            importedHosts: 10,
            skippedHosts: 20,
            failedLines: 30,
            importedListings: 400,
            errors: 500);

        counts.LineCount.ShouldBe(60);
    }
    
    [Theory]
    [InlineData(-1, 0, 0, 0, 0, "importedHosts")]
    [InlineData(0, -1, 0, 0, 0, "skippedHosts")]
    [InlineData(0, 0, -1, 0, 0, "failedLines")]
    [InlineData(0, 0, 0, -1, 0, "importedListings")]
    [InlineData(0, 0, 0, 0, -1, "errors")]
    public void Ctor_ShouldThrow_WhenAnyCounterIsNegative(
        int importedHosts,
        int skippedHosts,
        int failedLines,
        int importedListings,
        int errors,
        string expectedParamName)
    {
        var exception = Should.Throw<ArgumentException>(
            () => new ImportBatchCounts(importedHosts, skippedHosts, failedLines, importedListings, errors));

        exception.ParamName.ShouldBe(expectedParamName);
    }
}
