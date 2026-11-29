using BookingWeb.Application.Common.Results;
using BookingWeb.Application.Geocoding;

namespace BookingWeb.Application.Common.Interfaces;

public interface IGeocodingService
{
    Task<Result<IReadOnlyList<GeocodingCandidateDto>>> SearchAsync(string query, CancellationToken ct = default);

    Task<Result<ReverseGeocodingDto>> ReverseAsync(double latitude, double longitude, CancellationToken ct = default);
}
