namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private readonly Dictionary<string, string> _exampleFiles = [];

    private void LoadExamples()
    {
        _exampleFiles.Clear();
        var example = _name[4..] + "Example.razor";
        var assembly = typeof(CatalogPlayground).Assembly;
        if (assembly.GetManifestResourceInfo("Playground." + example) is null) return;
        AddFile(example);
        AddFile(example + ".cs");
        if (_name is "OmniRequiredValidator" or "OmniEmailValidator" or "OmniLengthValidator"
            or "OmniCompareValidator" or "OmniRangeValidator" or "OmniRegexValidator" or "OmniCustomValidator" or "OmniDataAnnotationValidator" or "OmniValidationMessage" or "OmniPropertyGrid" or "OmniDataFormWizard"
            or "OmniForm" or "OmniFormField" or "OmniValidationSummary" or "OmniDataForm" or "OmniDataGridForm") AddFile("PlaygroundContact.cs");
        if (_name is "OmniPivotGrid" or "OmniDataFilter") AddFile("PlaygroundOrder.cs");
        if (_name == "OmniScheduler") AddFile("PlaygroundMeeting.cs");

        void AddFile(string file)
        {
            using var stream = assembly.GetManifestResourceStream("Playground." + file)
                ?? throw new InvalidOperationException($"Missing example: {file}");
            using var reader = new StreamReader(stream);
            _exampleFiles.Add(file, reader.ReadToEnd());
        }
    }

    private Task CopyFileAsync(string file) =>
        CopyTextAsync(_exampleFiles[file], $"{file} copiado.", "Selecione o conteúdo do arquivo para copiar.");
}
