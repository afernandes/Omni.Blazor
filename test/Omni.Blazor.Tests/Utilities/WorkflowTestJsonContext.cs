using System.Text.Json.Serialization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Utilities;

[JsonSerializable(typeof(WorkflowDocument<WorkflowTestPayload>))]
internal partial class WorkflowTestJsonContext : JsonSerializerContext;
