using System.Net;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

internal sealed class ConteudoArquivoComProgresso(byte[] dados, IProgress<TransferProgress> progresso, CancellationToken cancelamento) : HttpContent
{
    protected override bool TryComputeLength(out long length)
    {
        length = dados.Length;
        return true;
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, cancelamento);

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        using var origem = CancellationTokenSource.CreateLinkedTokenSource(cancelamento, cancellationToken);
        const int bloco = 64 * 1024;
        int enviados = 0;
        while (enviados < dados.Length)
        {
            int quantidade = Math.Min(bloco, dados.Length - enviados);
            await stream.WriteAsync(dados.AsMemory(enviados, quantidade), origem.Token);
            enviados += quantidade;
            progresso.Report(new(enviados, dados.Length));
        }
    }
}
