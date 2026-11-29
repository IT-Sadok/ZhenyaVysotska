namespace BookingWeb.Application.Profiles;

public sealed record UpdateProfileRequest(string FirstName, string LastName, string? Bio, string? AvatarUrl);