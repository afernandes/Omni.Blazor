using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Tests.Components.Inputs;

internal sealed class UploadBrowserFile(string name, long size = 1, Stream? source = null) : IBrowserFile
{
    public string Name => name;
    public long Size => size;
    public string ContentType => "text/plain";
    public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
    public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        => source ?? new MemoryStream([65], writable: false);
}
