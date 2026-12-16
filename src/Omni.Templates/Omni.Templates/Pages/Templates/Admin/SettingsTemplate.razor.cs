using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Admin;

public partial class SettingsTemplate
{
    private bool _require2fa = true;
    private bool _lockout = true;
    private bool _social;
    private bool _emailOrders = true;
    private bool _weekly;
}
