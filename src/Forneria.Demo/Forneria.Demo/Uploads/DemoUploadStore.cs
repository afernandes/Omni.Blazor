using System.Net;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Caching.Memory;

namespace Forneria.Demo.Uploads;

internal sealed class DemoUploadStore : IDisposable
{
    private const int MaxBytes = 10 * 1024 * 1024;
    internal const int MaxRequestBytes = MaxBytes + 64 * 1024;
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 32 * 1024 * 1024 });

    private static bool IsLocal(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } remote && IPAddress.IsLoopback(remote);

    internal static async Task<IResult> ReceiveAsync(HttpContext context, DemoUploadStore store, CancellationToken token)
    {
        var request = context.Request;
        // The server-side demo client sends a non-simple request. Do not accept browser form posts.
        if (!IsLocal(context) || request.Headers.ContainsKey("Origin")
            || request.Headers["X-Omni-Demo"] != "upload")
            return Results.NotFound();

        if (!request.HasFormContentType || request.ContentType is null
            || !request.ContentType.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest();

        if (request.ContentLength > MaxRequestBytes)
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(new FormOptions
            {
                BufferBody = true,
                BufferBodyLengthLimit = MaxRequestBytes,
                MultipartBodyLengthLimit = MaxRequestBytes,
                ValueCountLimit = 5
            }, token);
        }
        catch (BadHttpRequestException error)
        {
            return Results.StatusCode(error.StatusCode);
        }
        catch (InvalidDataException)
        {
            return Results.BadRequest();
        }
        catch (IOException) when (!token.IsCancellationRequested)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        if (form.Files.Count is < 1 or > 5 || form.Count != 0)
            return Results.BadRequest("Selecione até cinco arquivos.");

        long total = form.Files.Sum(file => file.Length);
        if (total > MaxBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        var files = new List<(string Name, string Type, byte[] Bytes)>();
        foreach (var file in form.Files)
        {
            if (file.Length == 0 || file.Name != "files") return Results.BadRequest();
            var bytes = new byte[checked((int)file.Length)];
            await using var input = file.OpenReadStream();
            await input.ReadExactlyAsync(bytes, token);
            string name = Path.GetFileName(file.FileName);
            string? type = DetectType(name, bytes);
            if (type is null) return Results.BadRequest("Envie arquivos PNG, JPEG ou PDF válidos.");
            files.Add((name, type, bytes));
        }

        // One entry per batch. No partial publication if validation or reading fails.
        token.ThrowIfCancellationRequested();
        var batch = Guid.NewGuid();
        store._cache.Set(batch, files, new MemoryCacheEntryOptions()
            .SetSize(total + 1024 * files.Count)
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(10)));
        if (!store._cache.TryGetValue(batch, out _))
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        return Results.Ok(files.Select((file, index) => new
        {
            name = file.Name,
            size = file.Bytes.Length,
            contentType = file.Type,
            url = $"/uploads/{batch:N}/{index}"
        }));
    }

    private static string? DetectType(string name, ReadOnlySpan<byte> bytes) =>
        Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".png" when bytes.StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]) => "image/png",
            ".jpg" or ".jpeg" when bytes.StartsWith((ReadOnlySpan<byte>)[255, 216, 255]) => "image/jpeg",
            ".pdf" when bytes.StartsWith("%PDF-"u8) => "application/pdf",
            _ => null
        };

    internal static IResult Download(HttpContext context, DemoUploadStore store, Guid batch, int index)
    {
        if (!IsLocal(context)
            || !store._cache.TryGetValue(batch, out List<(string Name, string Type, byte[] Bytes)>? files)
            || files is null || (uint)index >= (uint)files.Count)
            return Results.NotFound();

        var file = files[index];
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        return Results.File(file.Bytes, file.Type, file.Type == "application/pdf" ? "document.pdf" : null);
    }

    public void Dispose() => _cache.Dispose();
}
