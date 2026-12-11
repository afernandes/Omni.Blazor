using System.Text.Json.Serialization;
using Omni.Blazor.Models;

[JsonSerializable(typeof(WorkflowDocument<AotContact>))]
internal partial class AotWorkflowJsonContext : JsonSerializerContext;
