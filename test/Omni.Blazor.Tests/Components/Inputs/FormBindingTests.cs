using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class FormBindingTests : TestContextBase
{
    [Fact]
    public void Render_ExpressionRemoved_ClearsResolvedName()
    {
        var model = new { Brand = "#ff0000" };
        var cut = Render<OmniColorPicker>(p => p
            .Add(c => c.Value, model.Brand)
            .Add(c => c.ValueExpression, () => model.Brand));
        Assert.Equal("Brand", cut.Instance.ResolvedName);
        cut.Render(p => p.Add(c => c.ValueExpression, (System.Linq.Expressions.Expression<Func<string?>>?)null));
        Assert.Null(cut.Instance.ValueExpression);
        Assert.Equal(string.Empty, cut.Instance.ResolvedName);
        Assert.False(cut.Instance.HasFieldIdentifier);
        cut.Render(p => p.Add(c => c.Name, "explicit").Add(c => c.ValueExpression, () => model.Brand));
        Assert.Equal("explicit", cut.Instance.ResolvedName);
        Assert.Equal("Brand", cut.Instance.FieldId.FieldName);
    }

    [Fact]
    public async Task Render_FieldReplaced_ClearsOnlyOwnedErrorsAndCancelsPendingValidation()
    {
        var model = new { First = "a", Second = "b" };
        var context = new EditContext(model);
        var external = new ValidationMessageStore(context);
        var cut = Render<OmniTextBox>(p => p
            .AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => model.First)
            .Add(c => c.OnlyValidateIfDirty, false)
            .Add(c => c.Validation, (Func<string?, string?>)(_ => "owned")));
        var original = cut.Instance.FieldId;
        external.Add(original, "external");
        await cut.InvokeAsync(() => cut.Instance.ValidateAsync());
        Assert.Contains("owned", context.GetValidationMessages(original));

        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = default;
        cut.Render(p => p.Add(c => c.Validation, (Func<string?, CancellationToken, Task<string?>>)
            ((_, ct) => { token = ct; return pending.Task; })));
        var validation = cut.InvokeAsync(() => cut.Instance.ValidateAsync());
        cut.Render(p => p.Add(c => c.ValueExpression, () => model.Second));
        pending.SetResult("stale");
        await validation;
        Assert.True(token.IsCancellationRequested);
        Assert.Equal(["external"], context.GetValidationMessages());
        Assert.Equal("Second", cut.Instance.ResolvedName);
    }

    [Fact]
    public void Render_NameChanged_UpdatesRegistryWithoutRemovingReplacement()
    {
        var registry = (IOmniFormRegistry)new OmniForm<object>();
        var first = Render<OmniTextBox>(p => p.AddCascadingValue(registry).Add(c => c.Name, "old"));
        Assert.Same(first.Instance, registry.FindComponent("old"));
        first.Render(p => p.Add(c => c.Name, "new"));
        Assert.Null(registry.FindComponent("old"));
        Assert.Same(first.Instance, registry.FindComponent("new"));
        var second = Render<OmniTextBox>(p => p.AddCascadingValue(registry).Add(c => c.Name, "new"));
        first.Render(p => p.Add(c => c.Name, "last"));
        Assert.Same(second.Instance, registry.FindComponent("new"));
        first.Instance.Dispose();
        Assert.Null(registry.FindComponent("last"));
    }

    [Fact]
    public void Render_ExpressionClearedAndRebound_NotifiesOnlyBoundFields()
    {
        var model = new { First = "a", Second = "b" };
        var context = new EditContext(model);
        var registry = (IOmniFormRegistry)new OmniForm<object>();
        var notifications = new List<string>();
        context.OnFieldChanged += (_, e) => notifications.Add(e.FieldIdentifier.FieldName);
        var cut = Render<OmniTextBox>(p => p.AddCascadingValue(registry).AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => model.First));
        Assert.Same(cut.Instance, registry.FindComponent("First"));
        cut.Find("input").Input("one");
        cut.Render(p => p.Add(c => c.ValueExpression, (System.Linq.Expressions.Expression<Func<string?>>?)null));
        Assert.Null(registry.FindComponent("First"));
        cut.Find("input").Input("unbound");
        cut.Render(p => p.Add(c => c.ValueExpression, () => model.Second));
        Assert.Same(cut.Instance, registry.FindComponent("Second"));
        cut.Find("input").Input("two");
        cut.Instance.Dispose();
        Assert.Null(registry.FindComponent("First"));
        Assert.Null(registry.FindComponent("Second"));
        Assert.Equal(["First", "Second"], notifications);
    }
}
