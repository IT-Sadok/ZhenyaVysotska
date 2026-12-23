using BookingWeb.Application.Import.Parsing;
using FluentValidation;

namespace BookingWeb.Application.Import.Validators;

public sealed class ImportHostValidator : AbstractValidator<ImportHostDto>
{
    public ImportHostValidator()
    {
        RuleFor(x => x.ExternalId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(128);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(128);
    }
}
