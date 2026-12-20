using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniDataGridFormEditor<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem>
    where TItem : class
{
    // The form owns validation updates and the CRUD coordinator owns saving state.
    private EventCallback<MouseEventArgs> SubmitClick =>
        new(NonRenderingEventReceiver.Instance, (Func<Task>)SubmitAsync);
}
