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

const string renderer = """
    class Input : FormComponent<int>
    {
        string RootCss => "input " + Class;
        void Update()
        {
            _ = new CancellationTokenSource();
            ValueChanged.InvokeAsync(1);
        }
        void BuildRenderTree(RenderTreeBuilder b)
        {
            b.OpenElement(0, "div");
            b.AddAttribute(1, "aria-label", "Example");
            foreach (var item in Items) { b.OpenComponent<Item>(2); b.CloseComponent(); }
            foreach (var row in Rows) { b.OpenComponent<Row>(3); b.SetKey(row.Id); b.CloseComponent(); }
            b.CloseElement();
        }
    }
    """;

if (!ComponentRules.Inspect(renderer, generated: true).Select(d => d.Id).Order()
    .SequenceEqual(["OMNI003", "OMNI005", "OMNI006", "OMNI007", "OMNI008", "OMNI010"]))
    throw new InvalidOperationException("ComponentRules_GeneratedRenderer_DistinguishesKeyedLoops");

foreach (var project in new[] { "Omni.Blazor", "Omni.Blazor.Ai" })
{
    foreach (var file in Directory.EnumerateFiles(Path.Combine("src", project, "Components"), "*.cs", SearchOption.AllDirectories).Order())
    {
        foreach (var (id, line) in ComponentRules.Inspect(File.ReadAllText(file)))
            Console.WriteLine($"{file}({line}): info {id}");
    }
}

if (args is ["--razor", _, ..])
{
    var files = args.Skip(1).SelectMany(directory =>
            Directory.EnumerateFiles(directory, "*_razor.g.cs", SearchOption.AllDirectories))
        .Where(file => file.Split(Path.DirectorySeparatorChar).Contains("Components")).Order().ToArray();
    if (files.Length == 0)
        throw new InvalidOperationException("Build the component library with EmitCompilerGeneratedFiles enabled.");
    foreach (var file in files)
    {
        foreach (var (id, line) in ComponentRules.Inspect(File.ReadAllText(file), generated: true))
            Console.WriteLine($"{Path.GetFileName(file)}({line}): info {id}");
    }
    Console.WriteLine($"Inspected {files.Length} generated components.");
}
