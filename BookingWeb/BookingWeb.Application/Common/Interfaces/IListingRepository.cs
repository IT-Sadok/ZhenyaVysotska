using BookingWeb.Application.Common.Models;
using BookingWeb.Application.Listings;
using BookingWeb.Domain.Entities;

namespace BookingWeb.Application.Common.Interfaces;

public interface IListingRepository
{
    Task<Listing?> GetByIdAsync(Guid listingId, CancellationToken ct = default);

    Task<PublicListingDto?> GetPublicByIdAsync(Guid listingId, CancellationToken ct = default);
    
    Task<Listing?> GetByIdForHostAsync(Guid listingId, Guid hostId, CancellationToken ct = default);

    Task<PagedResult<HostListingDto>> GetByHostAsync(Guid hostId, PageRequest request, CancellationToken ct = default);

    Task<PagedResult<PublicListingDto>> SearchAsync(
        ListingSearchCriteria criteria, int page, int pageSize, CancellationToken ct = default);
    
    Task<IReadOnlyList<ListingMarkerDto>> GetMarkersAsync(
        ListingSearchCriteria criteria, int take, CancellationToken ct = default);

    Task<Listing?> GetByExternalIdAsync(
        string externalSource, string externalId, CancellationToken ct = default);

    Task<IReadOnlySet<string>> GetExistingExternalIdsAsync(
        string externalSource, IReadOnlyCollection<string> externalIds, CancellationToken ct = default);

    void Add(Listing listing);
}
