using System.Text.Json.Serialization;

namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

[JsonSerializable(typeof(Orcamento))]
internal partial class OrderDraftContext : JsonSerializerContext;
