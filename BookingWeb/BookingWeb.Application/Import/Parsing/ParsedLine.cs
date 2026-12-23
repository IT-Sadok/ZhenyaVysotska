using System.Diagnostics.CodeAnalysis;
using BookingWeb.Application.Common.Results;

namespace BookingWeb.Application.Import.Parsing;

public sealed record ParsedLine
{
    private ParsedLine(int lineNumber, ImportHostDto? host, Error? error)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(lineNumber);

        LineNumber = lineNumber;
        Host = host;
        Error = error;
    }

    public int LineNumber { get; }
    public ImportHostDto? Host { get; }
    public Error? Error { get; }

    [MemberNotNullWhen(true, nameof(Host))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Host is not null;

    public static ParsedLine Success(int lineNumber, ImportHostDto host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new ParsedLine(lineNumber, host, null);
    }

    public static ParsedLine Failure(int lineNumber, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new ParsedLine(lineNumber, null, error);
    }
}
