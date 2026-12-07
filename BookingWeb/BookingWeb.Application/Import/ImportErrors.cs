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
}
