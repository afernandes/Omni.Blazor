using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

public partial class DocumentViewerPage
{
    private const string Pasta = "_content/Forneria.Demo.Pages/documentos/";
    private Func<CancellationToken, ValueTask<DocumentSource>> _consulta = ConsultarComprovanteAsync;
    private (string Nome, string Formato, string Icone, Func<CancellationToken, ValueTask<DocumentSource>> Consultar)[] _anexos = [];
    private bool _simularFalha = true;

    protected override void OnInitialized()
    {
        _anexos =
        [
            ("Comprovante", "PDF", "file-text", ConsultarComprovanteAsync),
            ("Foto do café", "JPG · consulta de 3 s", "image", ConsultarFotoAsync),
            ("Instruções de retirada", "Texto · falha inicial", "file", ConsultarInstrucoesAsync)
        ];
    }

    private static ValueTask<DocumentSource> ConsultarComprovanteAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new DocumentSource("Comprovante do pedido #1843", DocumentKind.Pdf, Pasta + "comprovante-1843.pdf"));
    }

    private static async ValueTask<DocumentSource> ConsultarFotoAsync(CancellationToken token)
    {
        await Task.Delay(TimeSpan.FromSeconds(3), token);
        // Photo by Rachel Michetti, CC0, distributed in scikit-image as data/coffee.png.
        return new("Foto do café do pedido #1843", DocumentKind.Image, Pasta + "cafe-do-pedido.jpg");
    }

    private ValueTask<DocumentSource> ConsultarInstrucoesAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_simularFalha)
        {
            _simularFalha = false;
            throw new IOException("Falha de consulta simulada para o showcase.");
        }

        return ValueTask.FromResult(new DocumentSource("Instruções de retirada", DocumentKind.Text, Text:
            """
            Pedido #1843 · Retirada no balcão

            Separar dois cafés com leite e dois pães de queijo.
            Embalar os pães separadamente das bebidas.
            Conferir o número do pedido antes de entregar.
            """));
    }

    private const string CodigoExemplo = """
        <OmniDocumentViewer Provider="@_consulta" />

        // Ao selecionar um anexo, atribua o provider correspondente a _consulta.
        // O mesmo painel cancela a consulta anterior e descarta respostas atrasadas.
        private static async ValueTask<DocumentSource> ConsultarFotoAsync(CancellationToken token)
        {
            await Task.Delay(TimeSpan.FromSeconds(3), token);
            return new("Foto do café", DocumentKind.Image,
                "_content/Forneria.Demo.Pages/documentos/cafe-do-pedido.jpg");
        }
        """;
}
