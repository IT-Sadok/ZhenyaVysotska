using BookingWeb.Application.Import.Parsing;
using BookingWeb.Domain.ValueObjects;
using FluentValidation;

namespace BookingWeb.Application.Import.Validators;

public sealed class ImportListingValidator : AbstractValidator<ImportListingDto>
{
    public ImportListingValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.ExternalId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Region).MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);

        RuleFor(x => x.Latitude)
            .NotNull()
            .InclusiveBetween(GeoPoint.MinLatitude, GeoPoint.MaxLatitude);
        RuleFor(x => x.Longitude)
            .NotNull()
            .InclusiveBetween(GeoPoint.MinLongitude, GeoPoint.MaxLongitude);

        RuleFor(x => x.PricePerNight)
            .NotNull()
            .GreaterThan(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);

        RuleFor(x => x.MaxGuests)
            .NotNull()
            .InclusiveBetween(1, 50);

        RuleFor(x => x.CreatedAtUtc)
            .NotNull()
            .GreaterThanOrEqualTo(DateTimeOffset.UnixEpoch)
            .LessThanOrEqualTo(_ => timeProvider.GetUtcNow());
    }
}
