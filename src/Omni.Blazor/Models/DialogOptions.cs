using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Models;

public abstract class DialogOptionsBase
{
    public bool ShowTitle { get; set; } = true;
    public bool ShowClose { get; set; } = true;
    public string? Width { get; set; }
    public string? Height { get; set; }
    public string? Style { get; set; }
    public string? CssClass { get; set; }
    public bool CloseDialogOnOverlayClick { get; set; } = true;
    public bool CloseDialogOnEsc { get; set; } = true;
    public Func<Task<bool>>? CanClose { get; set; }
    public RenderFragment? TitleContent { get; set; }
}

public class DialogOptions : DialogOptionsBase
{
    /// <summary>Allow moving the dialog using the title bar or the move handle's arrow keys.</summary>
    public bool Draggable { get; set; }

    /// <summary>Allow resizing the dialog using the resize handle or its arrow keys.</summary>
    public bool Resizable { get; set; }

    /// <summary>Show a maximize and restore toggle in the title bar.</summary>
    public bool Maximizable { get; set; }
}

public class SideDialogOptions : DialogOptionsBase
{
    public SidePosition Position { get; set; } = SidePosition.Right;
    public bool ShowMask { get; set; } = true;
}

public class ConfirmOptions : DialogOptionsBase
{
    public string? OkButtonText { get; set; }
    public string? CancelButtonText { get; set; }
    public string? Icon { get; set; } = "alert-triangle";
}

public class AlertOptions : DialogOptionsBase
{
    public string? OkButtonText { get; set; }
    public string? Icon { get; set; }
}
