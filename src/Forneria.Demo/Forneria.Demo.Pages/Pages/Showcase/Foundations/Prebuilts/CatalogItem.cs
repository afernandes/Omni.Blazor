namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

internal sealed record CatalogItem(string Title, string Category, string File)
{
    public string ReadSource()
    {
        using var stream = typeof(CatalogItem).Assembly.GetManifestResourceStream($"Templates.{File}")
            ?? throw new InvalidOperationException(File);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
