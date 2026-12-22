using System.IO.Pipelines;
using System.Text;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal static class GridCsvWriter<TItem>
{
    internal static async Task ProduceCsvAsync(
        PipeWriter destination,
        IReadOnlyList<OmniDataGridColumn<TItem>> columns,
        IAsyncEnumerable<TItem> rows,
        CsvTextPolicy textPolicy,
        CancellationToken cancellationToken)
    {
        Exception? failure = null;
        try
        {
            await using var stream = destination.AsStream(leaveOpen: true);
            await using var writer = new StreamWriter(
                stream,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
                bufferSize: 16 * 1024,
                leaveOpen: true);

            WriteCsvRow(writer, columns, static column => (column.Title ?? string.Empty, false), textPolicy);
            var rowsSinceFlush = 0;
            await foreach (var item in rows.WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                WriteCsvRow(writer, columns, column =>
                {
                    object? value = column.TextSelector is { } textSelector ? textSelector(item) : column.Property?.Invoke(item);
                    bool numeric = column.TextSelector is null && value is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
                    return (value?.ToString() ?? string.Empty, numeric);
                }, textPolicy);
                if (++rowsSinceFlush < 64) continue;
                rowsSinceFlush = 0;
                await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            await destination.CompleteAsync(failure).ConfigureAwait(false);
        }
    }

    private static void WriteCsvRow(
        TextWriter writer,
        IReadOnlyList<OmniDataGridColumn<TItem>> columns,
        Func<OmniDataGridColumn<TItem>, (string Text, bool Numeric)> valueSelector,
        CsvTextPolicy textPolicy)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            if (index > 0) writer.Write(',');
            var value = valueSelector(columns[index]);
            WriteCsvCell(writer, Utilities.CsvSafety.Prepare(value.Text, textPolicy, value.Numeric));
        }
        writer.WriteLine();
    }

    internal static void WriteCsvCell(TextWriter writer, string value)
    {
        var span = value.AsSpan();
        if (span.IndexOfAny(",\"\r\n".AsSpan()) < 0)
        {
            writer.Write(span);
            return;
        }

        writer.Write('"');
        var segmentStart = 0;
        for (var index = 0; index < span.Length; index++)
        {
            if (span[index] != '"') continue;
            writer.Write(span[segmentStart..(index + 1)]);
            writer.Write('"');
            segmentStart = index + 1;
        }
        writer.Write(span[segmentStart..]);
        writer.Write('"');
    }
}
