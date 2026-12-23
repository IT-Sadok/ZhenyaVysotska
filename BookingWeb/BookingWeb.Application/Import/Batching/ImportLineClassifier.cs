using BookingWeb.Application.Common.Results;
using BookingWeb.Application.Import.Parsing;
using FluentValidation;
using FluentValidation.Results;

namespace BookingWeb.Application.Import.Batching;

public sealed class ImportLineClassifier
{
    private readonly IValidator<ImportHostDto> _hostValidator;
    private readonly IValidator<ImportListingDto> _listingValidator;

    public ImportLineClassifier(
        IValidator<ImportHostDto> hostValidator,
        IValidator<ImportListingDto> listingValidator)
    {
        _hostValidator = hostValidator;
        _listingValidator = listingValidator;
    }

    public ImportBatchItem Classify(ParsedLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (!line.IsSuccess)
        {
            return ImportBatchItem.CreateFailedLine(line.LineNumber, line.Error);
        }

        var host = line.Host;
        var hostResult = _hostValidator.Validate(host);
        if (!hostResult.IsValid)
        {
            return ImportBatchItem.CreateRejectedHost(line.LineNumber, host, WithDetails(ImportErrors.InvalidHost, hostResult));
        }

        var validListings = new List<ImportListingDto>();
        var listingErrors = new List<ImportLineError>();

        foreach (var listing in host.Listings ?? [])
        {
            if (listing is null)
            {
                listingErrors.Add(new ImportLineError(line.LineNumber, host.ExternalId, null,
                    ImportErrors.InvalidListing with { Description = "Listing is null." }));
                continue;
            }

            var listingResult = _listingValidator.Validate(listing);
            if (listingResult.IsValid)
            {
                validListings.Add(listing);
            }
            else
            {
                listingErrors.Add(new ImportLineError(line.LineNumber, host.ExternalId, listing.ExternalId,
                    WithDetails(ImportErrors.InvalidListing, listingResult)));
            }
        }

        return ImportBatchItem.CreateAccepted(line.LineNumber, host, validListings, listingErrors);
    }

    private static Error WithDetails(Error error, ValidationResult result) =>
        error with { Description = string.Join("; ", result.Errors.Select(failure => failure.ErrorMessage)) };
}
