using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Components;

internal sealed record UploadFileEntry(IBrowserFile File, string InputId);
