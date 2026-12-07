using BookingWeb.Application.Import.Identity;

namespace BookingWeb.Infrastructure.Identity;

internal sealed class PreparedImportUser : IPreparedImportUser
{
    public PreparedImportUser(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        User = user;
    }

    public ApplicationUser User { get; }

    public Guid UserId => User.Id;
}
