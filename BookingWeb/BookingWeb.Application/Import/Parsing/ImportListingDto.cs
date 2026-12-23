namespace BookingWeb.Application.Import.Parsing;

public sealed record ImportListingDto(
    string? ExternalId,
    string? Title,
    string? Description,
    string? Region,
    string? City,
    string? Address,
    double? Latitude,
    double? Longitude,
    decimal? PricePerNight,
    int? MaxGuests,
    DateTimeOffset? CreatedAtUtc);
