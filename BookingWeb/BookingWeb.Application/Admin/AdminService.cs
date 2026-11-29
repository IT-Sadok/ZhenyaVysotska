using BookingWeb.Application.Auth;
using BookingWeb.Application.Common.Interfaces;
using BookingWeb.Application.Common.Models;
using BookingWeb.Application.Common.Results;
using BookingWeb.Domain.Constants;

namespace BookingWeb.Application.Admin;

public sealed class AdminService : IAdminService
{
    private readonly IIdentityService _identityService;

    public AdminService(IIdentityService identityService)
    {
        _identityService = identityService;
    }
    
    public async Task<Result<PagedResult<UserDto>>> GetUsersAsync(UserFilterDto filter, CancellationToken ct)
    {
        var normalizedFilter = filter with { Role = Roles.GetExactRoleName(filter.Role) };
        
        return await _identityService.GetUsersAsync(normalizedFilter, ct);
    }
}