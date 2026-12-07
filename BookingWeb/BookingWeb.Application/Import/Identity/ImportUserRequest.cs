namespace BookingWeb.Application.Import.Identity;

public sealed record ImportUserRequest(Guid UserId, string Email);
