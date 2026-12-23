using BookingWeb.Application.Admin;
using BookingWeb.Application.Auth;
using BookingWeb.Application.Common.Models;
using BookingWeb.Application.Common.Results;
using BookingWeb.Application.Import.Identity;

namespace BookingWeb.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<Result<UserDto>> RegisterAsync(
        string email, string password, string firstName, string lastName,string role, 
        CancellationToken token = default);

    Task<Result<UserDto>> ValidateCredentialsAsync(
        string email, string password, CancellationToken token = default);
    
    Task<Result<UserDto>> AddToRoleAsync(Guid userId, string role, CancellationToken token = default);

    Task<Result<UserDto>> GetUserByIdAsync(Guid userId, CancellationToken ct = default);
    
    Task<PagedResult<UserDto>> GetUsersAsync(UserFilterDto filter, CancellationToken ct = default);

    Task<IReadOnlySet<string>> GetExistingEmailsAsync(
        IReadOnlyCollection<string> emails, CancellationToken ct = default);

    IReadOnlyList<IPreparedImportUser> PrepareImportUsers(
        IReadOnlyList<ImportUserRequest> users, string defaultPassword, CancellationToken ct = default);
    
    void StageImportUsers(IEnumerable<IPreparedImportUser> preparedUsers);
}