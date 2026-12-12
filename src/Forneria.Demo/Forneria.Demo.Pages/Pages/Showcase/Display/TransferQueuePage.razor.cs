using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

public partial class TransferQueuePage
{
    private const int LimiteArquivo = 2 * 1024 * 1024;
    private const int CapacidadeEnvios = 12;
    private readonly TransferQueueController _envios = new(CapacidadeEnvios, concurrency: 2);
    private readonly TransferQueueController _lote = new(capacity: 4, concurrency: 2);
    private readonly CancellationTokenSource _vida = new();
    private IReadOnlyList<IBrowserFile> _arquivos = [];
    private string? _avisoEnvio, _avisoLote;
    private int _selecao;
    private bool _preparando;

    [Inject] private HttpClient Http { get; set; } = default!;

    private void Selecionar(IReadOnlyList<IBrowserFile> arquivos) => _arquivos = arquivos;

    private void RemoverSelecao(IBrowserFile arquivo) =>
        _arquivos = _arquivos.Where(item => !ReferenceEquals(item, arquivo)).ToArray();

    private async Task EnviarAsync()
    {
        if (!Uploads.Enabled || _preparando || _arquivos.Count == 0) return;
        if (_arquivos.Any(arquivo => arquivo.Size == 0))
        {
            _avisoEnvio = "Remova os arquivos vazios antes de enviar.";
            return;
        }
        if (_envios.Items.Count + _arquivos.Count > CapacidadeEnvios)
        {
            _avisoEnvio = "Remova itens finalizados da fila para liberar espaço.";
            return;
        }

        _avisoEnvio = null;
        _preparando = true;
        var token = _vida.Token;
        try
        {
            // Keep a bounded, replayable source after the browser input is reset.
            var trabalhos = new List<TransferJob>();
            foreach (var arquivo in _arquivos)
            {
                var dados = new byte[checked((int)arquivo.Size)];
                await using var origem = arquivo.OpenReadStream(LimiteArquivo, token);
                await origem.ReadExactlyAsync(dados, token);
                string nome = arquivo.Name;
                trabalhos.Add(new(Guid.NewGuid().ToString("N"), nome,
                    (progresso, ct) => EnviarArquivoAsync(nome, dados, progresso, ct)));
            }
            token.ThrowIfCancellationRequested();
            foreach (var trabalho in trabalhos) _envios.Enqueue(trabalho);
            _arquivos = [];
            _selecao++;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            _avisoEnvio = "Não foi possível preparar a seleção. Selecione os arquivos novamente.";
        }
        finally { _preparando = false; }
    }

    private async Task EnviarArquivoAsync(string nome, byte[] dados, IProgress<TransferProgress> progresso, CancellationToken token)
    {
        using var formulario = new MultipartFormDataContent();
        formulario.Add(new ConteudoArquivoComProgresso(dados, progresso, token), "files", nome);
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/uploads") { Content = formulario };
        request.Headers.Add("X-Omni-Demo", "upload");
        using var resposta = await Http.SendAsync(request, token);
        resposta.EnsureSuccessStatusCode();
        if (resposta.Content.Headers.ContentType?.MediaType != "application/json")
            throw new InvalidOperationException("O endpoint de upload não confirmou o envio.");
    }

    private void IniciarLote()
    {
        var anteriores = _lote.Items;
        if (anteriores.Any(item => !item.CanRetry && item.State != TransferState.Completed))
        {
            _avisoLote = "Aguarde o fim das cópias ou cancele as ativas antes de iniciar outro lote.";
            return;
        }
        _avisoLote = null;
        foreach (var item in anteriores) _lote.Remove(item.Id);
        foreach (string nome in new[] { "Pedidos.csv", "Produtos.csv", "Estoque.csv", "Clientes.csv" })
        {
            bool falhar = nome == "Produtos.csv";
            _lote.Enqueue(new(nome, nome, async (progresso, token) =>
            {
                const int tamanho = 256 * 1024;
                const int bloco = 8 * 1024;
                using var origem = new MemoryStream(new byte[tamanho], writable: false);
                using var destino = new MemoryStream(tamanho);
                byte[] buffer = new byte[bloco];
                while (origem.Position < origem.Length)
                {
                    await Task.Delay(220, token);
                    int lidos = await origem.ReadAsync(buffer, token);
                    await destino.WriteAsync(buffer.AsMemory(0, lidos), token);
                    progresso.Report(new(destino.Length, origem.Length));
                    if (falhar && destino.Length >= tamanho / 2)
                    {
                        falhar = false;
                        throw new IOException("Falha demonstrativa na cópia de Produtos.csv.");
                    }
                }
            }));
        }
    }

    public async ValueTask DisposeAsync()
    {
        _vida.Cancel();
        await Task.WhenAll(_envios.DisposeAsync().AsTask(), _lote.DisposeAsync().AsTask());
        _vida.Dispose();
    }

    private const string CodigoEnvio = """
        <OmniFileUpload Multiple="true" MaxFileCount="4" MaxFileSize="2097152"
                        OnFilesSelected="Selecionar" OnFileRemoved="RemoverSelecao" />
        <OmniButton OnClick="@(_ => EnviarAsync())">Enviar arquivos</OmniButton>
        <OmniTransferQueue Controller="@_envios" Title="Envios ao servidor" />
        """;

    private const string CodigoLote = """
        private readonly TransferQueueController _lote = new(capacity: 4, concurrency: 2);

        // Cada operação recebe seu próprio progresso e token. Uma nova tentativa chama CopiarAsync novamente.
        _lote.Enqueue(new TransferJob(id, nome, CopiarAsync));
        """;
}
