using BookingWeb.Application.Import.Parsing;

namespace BookingWeb.Application.Import.Batching;

public sealed class ImportBatchDeduplicator
{
    private readonly HashSet<string> _emails = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _hostExternalIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _listingExternalIds = new(StringComparer.Ordinal);

    public ImportBatchItem Apply(ImportBatchItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!item.HasHost)
        {
            return item;
        }

        var host = item.Host;

        if (_hostExternalIds.Contains(host.ExternalId!))
        {
            return ImportBatchItem.CreateRejectedHost(item.LineNumber, host, ImportErrors.DuplicateHostInFile, item.Errors);
        }

        if (_emails.Contains(host.Email!))
        {
            return ImportBatchItem.CreateRejectedHost(item.LineNumber, host, ImportErrors.DuplicateEmailInFile, item.Errors);
        }

        _hostExternalIds.Add(host.ExternalId!);
        _emails.Add(host.Email!);

        var uniqueListings = new List<ImportListingDto>(item.Listings.Count);
        var errors = new List<ImportLineError>(item.Errors);

        foreach (var listing in item.Listings)
        {
            if (_listingExternalIds.Add(listing.ExternalId!))
            {
                uniqueListings.Add(listing);
            }
            else
            {
                errors.Add(new ImportLineError(item.LineNumber, host.ExternalId, listing.ExternalId,
                    ImportErrors.DuplicateListingInFile));
            }
        }

        return uniqueListings.Count == item.Listings.Count
            ? item
            : ImportBatchItem.CreateAccepted(item.LineNumber, host, uniqueListings, errors);
    }

    public void Reset()
    {
        _emails.Clear();
        _hostExternalIds.Clear();
        _listingExternalIds.Clear();
    }
}
