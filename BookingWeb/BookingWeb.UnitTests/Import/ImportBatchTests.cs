using BookingWeb.Application.Import.Batching;
using Shouldly;
using static BookingWeb.UnitTests.Import.ImportTestData;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportBatchTests
{
    [Fact]
    public void Ctor_ShouldThrow_WhenItemsAreEmpty()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new ImportBatch([]));
    }

    [Fact]
    public void Ctor_ShouldSumCounts_WhenItemsAreMixed()
    {
        var classifier = CreateClassifier();
        var items = new[]
        {
            classifier.Classify(Line(2, Host("h-1", null, Listing("l-1")))),
            classifier.Classify(BrokenLine(4)),
            classifier.Classify(Line(9, Host("h-2")))
        };

        var batch = new ImportBatch(items);

        batch.LineCount.ShouldBe(3);
        batch.HostCount.ShouldBe(2);
        batch.RowCount.ShouldBe(4 + 1 + 3);
        batch.FirstLineNumber.ShouldBe(2);
        batch.LastLineNumber.ShouldBe(9);
        batch.Errors.ShouldHaveSingleItem().LineNumber.ShouldBe(4);
    }
}
