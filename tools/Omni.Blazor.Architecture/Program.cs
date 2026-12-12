using Omni.Blazor.Architecture;

if (args is ["--model", var path])
{
    Console.WriteLine(ModelReader.Extract(File.ReadAllText(path)));
    return;
}

const string sample = """
    class Example
    {
        [Parameter] public string Text { get; set; }
        [Inject] private Microsoft.JSInterop.IJSRuntime JS { get; set; }
        async void Refresh() => Console.WriteLine(DateTime.Now);
        /// <summary>Documented parameter</summary>
        [Parameter] public string Label { get; set; }
        Task LoadAsync() => Task.CompletedTask;
        string Literal => "DateTime.Today";
    }
    """;

if (!ComponentRules.Inspect(sample).Select(d => d.Id).SequenceEqual(["OMNI001", "OMNI002", "OMNI004", "OMNI009"]))
    throw new InvalidOperationException("ComponentRules_MixedSample_ReturnsOnlyExpectedDiagnostics");

foreach (var project in new[] { "Omni.Blazor", "Omni.Blazor.Ai" })
{
    foreach (var file in Directory.EnumerateFiles(Path.Combine("src", project, "Components"), "*.cs", SearchOption.AllDirectories).Order())
    {
        foreach (var (id, line) in ComponentRules.Inspect(File.ReadAllText(file)))
            Console.WriteLine($"{file}({line}): info {id}");
    }
}
