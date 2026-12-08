using BookingWeb.Application.Import;
using BookingWeb.Application.Import.Batching;
using Shouldly;
using static BookingWeb.UnitTests.Import.ImportTestData;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportBatchDeduplicatorTests
{
    private readonly ImportBatchDeduplicator _deduplicator = new();

    [Fact]
    public void Apply_ShouldReturnSameItem_WhenItemHasNoDuplicates()
    {
        var item = Accepted(1, Host("h-1", null, Listing("l-1")));

        _deduplicator.Apply(item).ShouldBeSameAs(item);
    }

    [Fact]
    public void Apply_ShouldPassThroughLineError_WhenItemHasNoHost()
    {
        var item = CreateClassifier().Classify(BrokenLine(1));

        _deduplicator.Apply(item).ShouldBeSameAs(item);
    }

    [Fact]
    public void Apply_ShouldRejectHost_WhenHostExternalIdRepeats()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", "a@example.com")));

        var result = _deduplicator.Apply(Accepted(2, Host("h-1", "b@example.com", Listing("l-1"))));

        result.HasHost.ShouldBeFalse();
        result.Errors[0].ShouldBe(new ImportLineError(2, "h-1", null, ImportErrors.DuplicateHostInFile));
        result.Errors[1].ShouldBe(new ImportLineError(2, "h-1", "l-1", ImportErrors.HostRejected));
    }

    [Fact]
    public void Apply_ShouldRejectHost_WhenEmailRepeatsInDifferentCase()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", "Olena@Example.com")));

        var result = _deduplicator.Apply(Accepted(2, Host("h-2", "olena@example.COM")));

        result.HasHost.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem().Error.ShouldBe(ImportErrors.DuplicateEmailInFile);
    }

    [Fact]
    public void Apply_ShouldTreatExternalIdsAsCaseSensitive_WhenOnlyCaseDiffers()
    {
        _deduplicator.Apply(Accepted(1, Host("H-1", "a@example.com", Listing("L-1"))));

        var result = _deduplicator.Apply(Accepted(2, Host("h-1", "b@example.com", Listing("l-1"))));

        result.HasHost.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void Apply_ShouldReportDuplicateHost_WhenBothHostIdAndEmailRepeat()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", "a@example.com")));

        var result = _deduplicator.Apply(Accepted(2, Host("h-1", "a@example.com")));

        result.Errors.ShouldHaveSingleItem().Error.ShouldBe(ImportErrors.DuplicateHostInFile);
    }

    [Fact]
    public void Apply_ShouldNotClaimKeys_WhenHostIsRejected()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", "a@example.com")));
        _deduplicator.Apply(Accepted(2, Host("h-1", "b@example.com", Listing("l-1"))));

        var result = _deduplicator.Apply(Accepted(3, Host("h-3", "b@example.com", Listing("l-1"))));

        result.HasHost.ShouldBeTrue();
        result.Listings.ShouldHaveSingleItem();
    }

    [Fact]
    public void Apply_ShouldDropOnlyRepeatedListing_WhenListingExternalIdRepeatsAcrossHosts()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", null, Listing("l-1"))));

        var result = _deduplicator.Apply(Accepted(2, Host("h-2", null, Listing("l-1"), Listing("l-2"))));

        result.HasHost.ShouldBeTrue();
        result.Listings.ShouldHaveSingleItem().ExternalId.ShouldBe("l-2");
        result.Errors.ShouldHaveSingleItem()
            .ShouldBe(new ImportLineError(2, "h-2", "l-1", ImportErrors.DuplicateListingInFile));
    }

    [Fact]
    public void Apply_ShouldDropRepeatedListing_WhenListingExternalIdRepeatsWithinHost()
    {
        var result = _deduplicator.Apply(Accepted(1, Host("h-1", null, Listing("l-1"), Listing("l-1"))));

        result.Listings.ShouldHaveSingleItem();
        result.Errors.ShouldHaveSingleItem().Error.ShouldBe(ImportErrors.DuplicateListingInFile);
    }

    [Fact]
    public void Apply_ShouldNotChangeRowCount_WhenListingIsDropped()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", null, Listing("l-1"))));
        var item = Accepted(2, Host("h-2", null, Listing("l-1"), Listing("l-2")));

        var result = _deduplicator.Apply(item);

        result.RowCount.ShouldBe(item.RowCount);
    }

    [Fact]
    public void Apply_ShouldKeepValidationErrors_WhenHostIsRejectedAsDuplicate()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", "a@example.com")));
        var item = Accepted(2, Host("h-1", "b@example.com", Listing("l-1"), InvalidListing("l-2")));

        var result = _deduplicator.Apply(item);

        result.Errors.Select(e => (e.Error.Code, e.ListingExternalId)).ShouldBe([
            (ImportErrors.DuplicateHostInFile.Code, null),
            (ImportErrors.InvalidListing.Code, "l-2"),
            (ImportErrors.HostRejected.Code, "l-1")
        ]);
    }

    [Fact]
    public void Apply_ShouldAcceptRepeatedKeys_WhenResetWasCalled()
    {
        _deduplicator.Apply(Accepted(1, Host("h-1", "a@example.com", Listing("l-1"))));

        _deduplicator.Reset();
        var result = _deduplicator.Apply(Accepted(2, Host("h-1", "a@example.com", Listing("l-1"))));

        result.HasHost.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }
}
