using System.Runtime.CompilerServices;
using System.Text.Json;

namespace BookingWeb.Application.Import.Parsing;

public sealed class ImportLineReader
{
    private static readonly JsonSerializerOptions CamelOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async IAsyncEnumerable<ParsedLine> ReadAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var streamReader = new StreamReader(stream, leaveOpen: true);
        int lineNumber = 0;

        while (await streamReader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            yield return ParseLine(lineNumber, line);
        }
    }

    private static ParsedLine ParseLine(int lineNumber, string line)
    {
        try
        {
            var hostDto = JsonSerializer.Deserialize<ImportHostDto>(line, CamelOptions);
            if (hostDto is null)
            {
                return ParsedLine.Failure(lineNumber, ImportErrors.InvalidJson);
            }

            return ParsedLine.Success(lineNumber, hostDto);
        }
        catch (JsonException)
        {
            return ParsedLine.Failure(lineNumber, ImportErrors.InvalidJson);
        }
    }
}