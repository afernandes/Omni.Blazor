using System.Text.Json.Serialization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

[JsonSerializable(typeof(WorkflowDocument<EtapaFluxo>))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal partial class WorkflowDemoJsonContext : JsonSerializerContext;
