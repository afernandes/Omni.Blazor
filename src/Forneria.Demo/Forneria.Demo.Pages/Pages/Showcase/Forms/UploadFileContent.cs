using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Forms;

namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

internal sealed class UploadFileContent : HttpContent
{
    private readonly IBrowserFile _file;
    private readonly long _offset;
    private readonly long _total;
    private readonly Func<int, Task> _report;
    private readonly CancellationToken _lifetime;

    internal UploadFileContent(IBrowserFile file, long offset, long total, Func<int, Task> report, CancellationToken lifetime)
    {
        _file = file;
        _offset = offset;
        _total = total;
        _report = report;
        _lifetime = lifetime;
        Headers.ContentType = MediaTypeHeaderValue.TryParse(file.ContentType, out var type)
            ? type : new MediaTypeHeaderValue("application/octet-stream");
    }

    protected override bool TryComputeLength(out long length)
    {
        length = _file.Size;
        return true;
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, _lifetime);

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(_lifetime, cancellationToken);
        var token = linked.Token;
        token.ThrowIfCancellationRequested();
        await using var source = _file.OpenReadStream(10L * 1024 * 1024, token);
        var buffer = new byte[32 * 1024];
        long remaining = _file.Size;
        long sent = _offset;
        int previous = -1;
        while (await source.ReadAsync(buffer.AsMemory(), token) is > 0 and var count)
        {
            if (count > remaining)
                throw new InvalidDataException("The upload exceeded its declared size.");
            remaining -= count;
            await stream.WriteAsync(buffer.AsMemory(0, count), token);
            sent += count;
            int percent = (int)Math.Min(100, sent * 100 / Math.Max(1, _total));
            if (percent == previous) continue;
            previous = percent;
            await _report(percent);
        }
        token.ThrowIfCancellationRequested();
        if (remaining != 0)
            throw new InvalidDataException("The upload ended before its declared size.");
    }
}
