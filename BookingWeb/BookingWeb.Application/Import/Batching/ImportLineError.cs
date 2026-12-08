using BookingWeb.Application.Common.Results;

namespace BookingWeb.Application.Import.Batching;

public sealed record ImportLineError(
    int LineNumber,
    string? HostExternalId,
    string? ListingExternalId,
    Error Error);
