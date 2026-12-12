using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;

namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public partial class UploadPage
{
    private bool _uploading;
    private int _pendingCount;
    private readonly List<UploadedFile> _uploaded = new();

    private async Task UploadAsync(IReadOnlyList<IBrowserFile> files)
    {
        if (!Uploads.Enabled || _uploading || files.Count == 0) return;
        if (files.Sum(file => file.Size) > 10L * 1024 * 1024)
        {
            Toast.Error("Falha no upload", "O lote excede o limite de 10 MiB.");
            return;
        }
        _uploading = true;
        _pendingCount = files.Count;
        StateHasChanged();

        try
        {
            using var content = new MultipartFormDataContent();
            foreach (var f in files)
            {
                // Cap at 10 MB to match server policy and avoid SignalR throttling.
                var stream = f.OpenReadStream(maxAllowedSize: 10L * 1024 * 1024);
                var streamContent = new StreamContent(stream);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrEmpty(f.ContentType) ? "application/octet-stream" : f.ContentType);
                content.Add(streamContent, "files", f.Name);
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/uploads") { Content = content };
            request.Headers.Add("X-Omni-Demo", "upload");
            using var resp = await Http.SendAsync(request);
            if (!resp.IsSuccessStatusCode)
            {
                var msg = await resp.Content.ReadAsStringAsync();
                Toast.Error("Falha no upload", string.IsNullOrEmpty(msg) ? resp.ReasonPhrase : msg);
                return;
            }

            var saved = await resp.Content.ReadFromJsonAsync<List<UploadedFile>>();
            if (saved is null || saved.Count != files.Count)
            {
                Toast.Error("Falha no upload", "O servidor não confirmou o lote completo.");
                return;
            }
            _uploaded.InsertRange(0, saved);
            Toast.Success("Upload concluído", $"{saved.Count} arquivo(s) disponível(is) temporariamente");
        }
        catch (Exception)
        {
            Toast.Error("Erro no upload", "Não foi possível concluir o envio.");
        }
        finally
        {
            _uploading = false;
            _pendingCount = 0;
            StateHasChanged();
        }
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:N1} KB";
        return $"{bytes / (1024.0 * 1024):N1} MB";
    }
}
