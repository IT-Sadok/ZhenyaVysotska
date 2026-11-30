using BookingWeb.Application.Auth;
using BookingWeb.Application.Common.Models;
using BookingWeb.Application.Common.Results;

namespace BookingWeb.Application.Admin;

public interface IAdminService
{
    Task<Result<PagedResult<UserDto>>> GetUsersAsync(UserFilterDto filter, CancellationToken ct);
}