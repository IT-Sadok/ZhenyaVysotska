using BookingWeb.Domain.Entities;

namespace BookingWeb.Application.Common.Interfaces;

public interface IUserProfileRepository
{
    Task<UserProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    Task<UserProfile?> GetByExternalIdAsync(
        string externalSource, string externalId, CancellationToken ct = default);

    Task<IReadOnlyDictionary<string, Guid>> GetUserIdsByExternalIdsAsync(
        string externalSource, IReadOnlyCollection<string> externalIds, CancellationToken ct = default);

    void Add(UserProfile profile);
}