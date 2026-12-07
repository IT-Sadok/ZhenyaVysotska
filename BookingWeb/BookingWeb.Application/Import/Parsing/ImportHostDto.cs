namespace BookingWeb.Application.Import.Parsing;

public sealed record ImportHostDto(
    string? ExternalId,
    string? Email,
    string? FirstName,
    string? LastName,
    IReadOnlyList<ImportListingDto>? Listings);
