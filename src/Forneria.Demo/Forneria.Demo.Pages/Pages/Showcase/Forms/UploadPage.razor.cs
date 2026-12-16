using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;

namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public partial class UploadPage : IDisposable
{
    private CancellationTokenSource? _sending;
    private bool _uploading => _sending is not null;
    private bool _disposed;
    private int _progress;
    private int _batch;
    private string? _outcome;
    private int _pendingCount;
    private readonly List<UploadedFile> _uploaded = new();

    private async Task UploadAsync(IReadOnlyList<IBrowserFile> files)
    {
        if (_disposed || !Uploads.Enabled || _uploading || files.Count == 0) return;
        long total = files.Sum(file => file.Size);
        if (total > 10L * 1024 * 1024)
        {
            Toast.Error("Falha no upload", "O lote excede o limite de 10 MiB.");
            return;
        }
        using var sending = new CancellationTokenSource();
        _sending = sending;
        var token = sending.Token;
        _outcome = null;
        _progress = 0;
        _pendingCount = files.Count;
        StateHasChanged();

        try
        {
            using var content = new MultipartFormDataContent();
            long offset = 0;
            foreach (var file in files)
            {
                var part = new UploadFileContent(file, offset, total, ReportProgressAsync, token);
                content.Add(part, "files", file.Name);
                offset += file.Size;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/uploads") { Content = content };
            request.Headers.Add("X-Omni-Demo", "upload");
            using var resp = await Http.SendAsync(request, token);
            token.ThrowIfCancellationRequested();
            if (!resp.IsSuccessStatusCode)
            {
                var msg = await resp.Content.ReadAsStringAsync(token);
                Toast.Error("Falha no upload", string.IsNullOrEmpty(msg) ? resp.ReasonPhrase : msg);
                return;
            }

            var saved = await resp.Content.ReadFromJsonAsync<List<UploadedFile>>(token);
            token.ThrowIfCancellationRequested();
            if (saved is null || saved.Count != files.Count)
            {
                Toast.Error("Falha no upload", "O servidor não confirmou o lote completo.");
                return;
            }
            _batch++;
            _uploaded.InsertRange(0, saved);
            Toast.Success("Upload concluído", $"{saved.Count} arquivo(s) disponível(is) temporariamente");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            _outcome = "Envio interrompido. O lote não foi confirmado.";
        }
        catch (Exception)
        {
            if (!_disposed) Toast.Error("Erro no upload", "Não foi possível concluir o envio.");
        }
        finally
        {
            _sending = null;
            _pendingCount = 0;
        }
    }

    private Task ReportProgressAsync(int percent) => InvokeAsync(() =>
    {
        if (_disposed || _sending is not { IsCancellationRequested: false } || percent <= _progress) return;
        _progress = percent;
        StateHasChanged();
    });

    private void CancelUpload() => _sending?.Cancel();

    public void Dispose()
    {
        _disposed = true;
        CancelUpload();
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:N1} KB";
        return $"{bytes / (1024.0 * 1024):N1} MB";
    }
}
