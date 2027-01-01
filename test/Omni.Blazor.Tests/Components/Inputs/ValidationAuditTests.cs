using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class ValidationAuditTests : TestContextBase
{
    [Fact]
    public async Task NotifyValidationStateChanged_UnrelatedField_PreservesDefaultMarkup()
    {
        var context = new EditContext(new object());
        var messages = new ValidationMessageStore(context);
        var probes = new List<Action>();

        void Observe<T>(IRenderedComponent<T> view) where T : IComponent
        {
            // bUnit renews handler and element reference IDs even when the DOM semantics are identical.
            string Snapshot() => System.Text.RegularExpressions.Regex.Replace(
                view.Markup, @"blazor:(on[a-z]+|elementReference)=""[^""]*""", "blazor:$1");
            var before = Snapshot();
            var initial = view.RenderCount;
            probes.Add(() =>
            {
                Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                    $"Audit {typeof(T).Name} {view.RenderCount - initial} renders");
                Assert.Equal(before, Snapshot());
            });
        }

        Observe(Render<OmniPromptInput>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniQtyStepper>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniRadioGroup<string>>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniRating>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniRecurrenceEditor>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniSecurityCode>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniSignaturePad>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniSlider>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniTagInput>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniVirtualKeyboard>(p => p.AddCascadingValue(context)));
        Observe(Render<OmniHtmlEditor>(p => p.AddCascadingValue(context)));
        var definition = new DataFormLookupDefinition<object, string, string>(
            x => x, x => x, ["A"], null, null, [], false, false, 10, 100, 2,
            null, null, null, null, null, null, null, null);
        var driver = Render<OmniDataFormLookupEditor<object, string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.Model, context.Model).Add(c => c.LookupDefinition, definition));
        Observe(driver);
        messages.Add(new FieldIdentifier(context.Model, "Other"), "Unrelated");
        await driver.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal(12, probes.Count);
        foreach (var check in probes) check();
    }
}
