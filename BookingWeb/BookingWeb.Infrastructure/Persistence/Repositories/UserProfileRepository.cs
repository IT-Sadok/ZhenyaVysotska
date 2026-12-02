using BookingWeb.Application.Common.Interfaces;
using BookingWeb.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingWeb.Infrastructure.Persistence.Repositories;

public sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly ApplicationDbContext _db;

    public UserProfileRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<UserProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        => _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<UserProfile?> GetByExternalIdAsync(
        string externalSource, string externalId, CancellationToken ct = default)
    {
        return _db.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ExternalSource == externalSource && p.ExternalId == externalId, ct);
    }

    public async Task<IReadOnlyDictionary<string, Guid>> GetUserIdsByExternalIdsAsync(
        string externalSource, IReadOnlyCollection<string> externalIds, CancellationToken ct = default)
    {
        if (externalIds.Count == 0)
        {
            return new Dictionary<string, Guid>();
        }

        return await _db.UserProfiles
            .AsNoTracking()
            .Where(p => p.ExternalSource == externalSource && externalIds.Contains(p.ExternalId!))
            .Select(p => new { ExternalId = p.ExternalId!, p.UserId })
            .ToDictionaryAsync(p => p.ExternalId, p => p.UserId, ct);
    }

    public void Add(UserProfile profile)
    {
        _db.UserProfiles.Add(profile);
    }
}
