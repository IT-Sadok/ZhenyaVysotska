using System.Security.Cryptography;
using BookingWeb.Application.Admin;
using BookingWeb.Application.Auth;
using BookingWeb.Application.Common.Interfaces;
using BookingWeb.Application.Common.Models;
using BookingWeb.Application.Common.Results;
using BookingWeb.Application.Import.Identity;
using BookingWeb.Domain.Entities;
using BookingWeb.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookingWeb.Infrastructure.Identity;

public sealed class IdentityService : IIdentityService
{
    private static readonly int DefaultMaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
    
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserProfileRepository _userProfiles;
    private readonly IUserRepository _users;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
    private readonly ILookupNormalizer _normalizer;
    private readonly ApplicationDbContext _db;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        IUnitOfWork unitOfWork,
        IUserProfileRepository userProfiles,
        IUserRepository users,
        IPasswordHasher<ApplicationUser> passwordHasher,
        ILookupNormalizer normalizer,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _userProfiles = userProfiles;
        _users = users;
        _passwordHasher = passwordHasher;
        _normalizer = normalizer;
        _db = db;
    }

    public async Task<Result<UserDto>> RegisterAsync(
        string email, string password, string firstName, string lastName, string role,
        CancellationToken ct = default)
    {
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return AuthErrors.EmailAlreadyUsed;
        }

        await using var transaction = await _unitOfWork.BeginTransactionAsync(ct);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = email
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return UserErrors.RegistrationFailed(Describe(createResult));
        }

        var addRoleResult = await _userManager.AddToRoleAsync(user, role);
        if (!addRoleResult.Succeeded)
        {
            return UserErrors.RoleAssignmentFailed(Describe(addRoleResult));
        }

        _userProfiles.Add(UserProfile.Create(user.Id, firstName, lastName));
        await _unitOfWork.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return await ToUserDtoAsync(user);
    }

    public async Task<Result<UserDto>> ValidateCredentialsAsync(
        string email, string password, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, password))
        {
            return AuthErrors.InvalidCredentials;
        }

        return await ToUserDtoAsync(user);
    }

    public async Task<Result<UserDto>> AddToRoleAsync(Guid userId, string role, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        if (!await _userManager.IsInRoleAsync(user, role))
        {
            var addRoleResult = await _userManager.AddToRoleAsync(user, role);
            if (!addRoleResult.Succeeded)
            {
                return UserErrors.RoleAssignmentFailed(Describe(addRoleResult));
            }
        }

        return await ToUserDtoAsync(user);
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        return await ToUserDtoAsync(user);
    }

    public Task<PagedResult<UserDto>> GetUsersAsync(UserFilterDto filter, CancellationToken ct = default)
    {
        return _users.GetUsersAsync(filter, ct);
    }

    public async Task<IReadOnlySet<string>> GetExistingEmailsAsync(
        IReadOnlyCollection<string> emails, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(emails);

        if (emails.Count == 0)
        {
            return new HashSet<string>();
        }

        var emailsByNormalized = emails
            .GroupBy(email => _normalizer.NormalizeEmail(email))
            .ToDictionary(group => group.Key, group => group.ToList());

        var normalizedEmails = emailsByNormalized.Keys.ToList();

        var existingNormalized = await _db.Users
            .AsNoTracking()
            .Where(user => user.NormalizedEmail != null && normalizedEmails.Contains(user.NormalizedEmail))
            .Select(user => user.NormalizedEmail!)
            .Distinct()
            .ToListAsync(ct);

        return existingNormalized
            .SelectMany(normalized => emailsByNormalized[normalized])
            .ToHashSet(StringComparer.Ordinal);
    }

    public IReadOnlyList<IPreparedImportUser> PrepareImportUsers(
        IReadOnlyList<ImportUserRequest> users, string defaultPassword, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultPassword);
        ArgumentNullException.ThrowIfNull(users);

        if (users.Count == 0)
        {
            return [];
        }

        var results = new IPreparedImportUser[users.Count];

        var options = new ParallelOptions
        {
            CancellationToken = ct,
            MaxDegreeOfParallelism = DefaultMaxDegreeOfParallelism
        };

        Parallel.ForEach(users, options, (request, _, index) =>
        {
            var user = new ApplicationUser
            {
                Id = request.UserId,
                Email = request.Email,
                UserName = request.Email,
                NormalizedEmail = _normalizer.NormalizeEmail(request.Email),
                NormalizedUserName = _normalizer.NormalizeName(request.Email),
                SecurityStamp = Convert.ToHexString(RandomNumberGenerator.GetBytes(20)),
                LockoutEnabled = true
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, defaultPassword);

            results[index] = new PreparedImportUser(user);
        });

        return results;
    }

    public void StageImportUsers(IEnumerable<IPreparedImportUser> preparedUsers)
    {
        ArgumentNullException.ThrowIfNull(preparedUsers);

        foreach (var prepared in preparedUsers)
        {
            if (prepared is not PreparedImportUser { User: var user })
            {
                throw new ArgumentException(
                    $"Only users returned by {nameof(PrepareImportUsers)} can be staged.", nameof(preparedUsers));
            }

            _db.Users.Add(user);
            _db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = SeedIds.HostRoleId });
        }
    }

    private async Task<UserDto> ToUserDtoAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new UserDto(user.Id, user.Email!, roles.ToList());
    }

    private static string Describe(IdentityResult result)
    {
        return string.Join("; ", result.Errors.Select(error => error.Description));
    }
}