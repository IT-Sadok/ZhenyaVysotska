using BookingWeb.Application.Common.Results;

namespace BookingWeb.Application.Import;

public static class ImportErrors
{
    public static readonly Error InvalidJson =
        new("Import.InvalidJson", "Line is not a valid host JSON object.");

    public static readonly Error InvalidHost =
        new("Import.InvalidHost", "Host record is invalid.");

    public static readonly Error InvalidListing =
        new("Import.InvalidListing", "Listing record is invalid.");

    public static readonly Error HostRejected =
        new("Import.HostRejected", "Listing skipped because its host was rejected.");

    public static readonly Error DuplicateEmailInFile =
        new("Import.DuplicateEmailInFile", "Another host in the file has the same email.");

    public static readonly Error DuplicateHostInFile =
        new("Import.DuplicateHostInFile", "Another host in the file has the same external id.");

    public static readonly Error DuplicateListingInFile =
        new("Import.DuplicateListingInFile", "Another listing in the file has the same external id.");
}
