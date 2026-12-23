using BookingWeb.Application.Import.Parsing;
using BookingWeb.Application.Listings;
using BookingWeb.Domain.Entities;
using BookingWeb.Domain.ValueObjects;

namespace BookingWeb.Application.Import;

public static class ImportMapper
{
    public static UserProfile ToUserProfile(ImportHostDto host, Guid userId, string externalSource)
    {
        var profile = UserProfile.Create(userId, host.FirstName!, host.LastName!);
        profile.SetExternalReference(externalSource, host.ExternalId!);
        return profile;
    }

    public static Listing ToListing(
        ImportListingDto dto,
        Guid hostId,
        string externalSource,
        ILocationObfuscator obfuscator)
    {
        var location = new GeoPoint(dto.Latitude!.Value, dto.Longitude!.Value);

        var listing = Listing.Create(
            hostId,
            dto.Title!,
            dto.Description,
            dto.Region,
            dto.City!,
            dto.Address!,
            location,
            obfuscator.Obfuscate(location),
            dto.PricePerNight!.Value,
            dto.MaxGuests!.Value,
            dto.CreatedAtUtc!.Value.ToUniversalTime());

        listing.SetExternalReference(externalSource, dto.ExternalId!);
        return listing;
    }
}
