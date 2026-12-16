namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

internal sealed record CatalogItem(string Title, string Category, string File)
{
    public string ReadSource() => Omni.Templates.Shared.TemplateSource.Read(Path.GetFileNameWithoutExtension(File));
}
