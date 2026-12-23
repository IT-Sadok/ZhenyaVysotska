using BookingWeb.Application.Import;
using BookingWeb.Application.Import.Batching;
using Shouldly;
using static BookingWeb.UnitTests.Import.ImportTestData;

namespace BookingWeb.UnitTests.Import;

public sealed class ImportLineClassifierTests
{
    private readonly ImportLineClassifier _classifier = CreateClassifier();

    [Fact]
    public void Classify_ShouldReturnLineError_WhenLineFailedToParse()
    {
        var item = _classifier.Classify(BrokenLine(7));

        item.HasHost.ShouldBeFalse();
        item.LineNumber.ShouldBe(7);
        var error = item.Errors.ShouldHaveSingleItem();
        error.ShouldBe(new ImportLineError(7, null, null, ImportErrors.InvalidJson));
        item.RowCount.ShouldBe(1);
    }

    [Fact]
    public void Classify_ShouldAcceptHostWithAllListings_WhenEverythingIsValid()
    {
        var host = Host("h-1", null, Listing("l-1"), Listing("l-2"));

        var item = _classifier.Classify(Line(1, host));

        item.HasHost.ShouldBeTrue();
        item.Listings.Select(l => l.ExternalId).ShouldBe(["l-1", "l-2"]);
        item.Errors.ShouldBeEmpty();
        item.RowCount.ShouldBe(ImportBatchItem.RowsPerHost + 2);
    }

    [Fact]
    public void Classify_ShouldAcceptHostWithNoListings_WhenListingsAreNull()
    {
        var host = Host("h-1") with { Listings = null };

        var item = _classifier.Classify(Line(1, host));

        item.HasHost.ShouldBeTrue();
        item.Listings.ShouldBeEmpty();
        item.Host.Listings.ShouldNotBeNull();
        item.RowCount.ShouldBe(ImportBatchItem.RowsPerHost);
    }

    [Fact]
    public void Classify_ShouldRejectHostAndReportEachListing_WhenHostIsInvalid()
    {
        var host = Host("h-1", "not-an-email", Listing("l-1"), Listing("l-2"));

        var item = _classifier.Classify(Line(3, host));

        item.HasHost.ShouldBeFalse();
        item.Errors.Count.ShouldBe(3);

        var hostError = item.Errors[0];
        hostError.LineNumber.ShouldBe(3);
        hostError.HostExternalId.ShouldBe("h-1");
        hostError.ListingExternalId.ShouldBeNull();
        hostError.Error.Code.ShouldBe(ImportErrors.InvalidHost.Code);
        hostError.Error.Description.ShouldContain("Email");

        item.Errors.Skip(1).ShouldAllBe(e => e.Error == ImportErrors.HostRejected && e.HostExternalId == "h-1");
        item.Errors.Skip(1).Select(e => e.ListingExternalId).ShouldBe(["l-1", "l-2"]);
        item.RowCount.ShouldBe(3);
    }

    [Fact]
    public void Classify_ShouldReportOnlyHostError_WhenInvalidHostHasNoListings()
    {
        var host = Host("h-1") with { FirstName = "", Listings = null };

        var item = _classifier.Classify(Line(1, host));

        item.Errors.ShouldHaveSingleItem().Error.Code.ShouldBe(ImportErrors.InvalidHost.Code);
    }

    [Fact]
    public void Classify_ShouldJoinAllValidationMessages_WhenHostHasSeveralProblems()
    {
        var host = Host("h-1") with { FirstName = "", LastName = "" };

        var item = _classifier.Classify(Line(1, host));

        var description = item.Errors[0].Error.Description;
        description.ShouldContain("First Name");
        description.ShouldContain("Last Name");
        description.ShouldContain("; ");
    }

    [Fact]
    public void Classify_ShouldKeepValidListingsAndReportInvalidOnes_WhenSomeListingsAreInvalid()
    {
        var host = Host("h-1", null, Listing("l-1"), InvalidListing("l-2"), Listing("l-3"));

        var item = _classifier.Classify(Line(5, host));

        item.HasHost.ShouldBeTrue();
        item.Listings.Select(l => l.ExternalId).ShouldBe(["l-1", "l-3"]);

        var error = item.Errors.ShouldHaveSingleItem();
        error.LineNumber.ShouldBe(5);
        error.HostExternalId.ShouldBe("h-1");
        error.ListingExternalId.ShouldBe("l-2");
        error.Error.Code.ShouldBe(ImportErrors.InvalidListing.Code);
        error.Error.Description.ShouldContain("Title");
        error.Error.Description.ShouldContain("Price Per Night");

        item.RowCount.ShouldBe(ImportBatchItem.RowsPerHost + 2 + 1);
    }

    [Fact]
    public void Classify_ShouldReportNullListing_WhenListingsArrayContainsNull()
    {
        var host = Host("h-1", null, Listing("l-1"), null!);

        var item = _classifier.Classify(Line(1, host));

        item.HasHost.ShouldBeTrue();
        item.Listings.ShouldHaveSingleItem().ExternalId.ShouldBe("l-1");
        var error = item.Errors.ShouldHaveSingleItem();
        error.ListingExternalId.ShouldBeNull();
        error.Error.Code.ShouldBe(ImportErrors.InvalidListing.Code);
    }

    [Fact]
    public void Classify_ShouldNotChangeOriginalHost_WhenListingsAreFiltered()
    {
        var host = Host("h-1", null, Listing("l-1"), InvalidListing("l-2"));

        _classifier.Classify(Line(1, host));

        host.Listings!.Count.ShouldBe(2);
    }
}
