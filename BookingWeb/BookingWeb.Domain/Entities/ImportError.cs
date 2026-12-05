using Ardalis.GuardClauses;

namespace BookingWeb.Domain.Entities;

public sealed class ImportError
{
    public Guid Id { get; private set; }
    public Guid ImportJobId { get; private set; }
    public int LineNumber { get; private set; }
    
    public string? HostExternalId { get; private set; }
    public string? ListingExternalId { get; private set; }
    
    public string Code { get; private set; } = null!;
    public string? Message { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    private ImportError() { }

    public static ImportError Create(
        Guid importJobId,
        int lineNumber,
        string? hostExternalId,
        string? listingExternalId,
        string code,
        string? message,
        DateTimeOffset createdAtUtc)
    {
        Guard.Against.Default(importJobId);
        Guard.Against.NegativeOrZero(lineNumber);
        Guard.Against.NullOrWhiteSpace(code);

        return new ImportError
        {
            Id = Guid.CreateVersion7(createdAtUtc),
            ImportJobId = importJobId,
            LineNumber = lineNumber,
            HostExternalId = NullIfBlank(hostExternalId),
            ListingExternalId = NullIfBlank(listingExternalId),
            Code = code.Trim(),
            Message = NullIfBlank(message),
            CreatedAtUtc = createdAtUtc
        };
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
