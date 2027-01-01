using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

internal sealed class EditorValidationHost : TestContextBase
{
    internal static readonly DataFormLookupDefinition<object, string, string> Definition = new(
        x => x, x => x, ["A"], null, null, [], false, false, 10, 100, 2,
        null, null, null, null, null, null, null, null);

    public List<Func<int>> Counters { get; } = [];
    public List<FieldIdentifier> Targets { get; } = [];

    public void Mount(EditContext context, int rows, List<WeakReference>? references = null)
    {
        void Observe<T>(IRenderedComponent<T> view) where T : IComponent
        {
            Counters.Add(() => view.RenderCount);
            references?.Add(new WeakReference(view.Instance));
        }

        void Add<T, TValue>() where T : FormComponent<TValue>
        {
            var field = new StrongBox<TValue>();
            var view = Render<T>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => field.Value));
            Observe(view);
            if (typeof(T) == typeof(OmniQtyStepper) || typeof(T) == typeof(OmniSwitch))
                Targets.Add(view.Instance.FieldId);
        }

        for (var row = 0; row < rows; row++)
        {
            Add<OmniTextBox, string>();
            Add<OmniTextArea, string>();
            var maskedTextBoxField = new StrongBox<string>();
            Observe(Render<OmniMaskedTextBox>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => maskedTextBoxField.Value)
                .Add(c => c.Mask, "99-99")));
            Add<OmniNumeric<int>, int>();
            Add<OmniPassword, string>();
            Add<OmniCheckBox, bool>();
            Add<OmniSwitch, bool>();
            Add<OmniSelect<string>, string>();
            Add<OmniAutoComplete<string>, string>();
            Add<OmniMultiSelect<string>, IEnumerable<string>>();
            Add<OmniDatePicker<DateOnly?>, DateOnly?>();
            Add<OmniCheckBoxList<string>, IEnumerable<string>>();
            Add<OmniListBox<string>, string>();
            Add<OmniMultiListBox<string>, IEnumerable<string>>();
            var lookupField = new StrongBox<string>();
            Observe(Render<OmniLookup<string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => lookupField.Value)
                .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x)));
            var multiLookupField = new StrongBox<IEnumerable<string>>();
            Observe(Render<OmniMultiLookup<string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => multiLookupField.Value)
                .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x)));
            var entityPickerField = new StrongBox<string>();
            Observe(Render<OmniEntityPicker<string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => entityPickerField.Value)
                .Add(c => c.Items, new[] { "A" }).Add(c => c.KeySelector, x => x).Add(c => c.TextSelector, x => x)));
            Add<OmniTreeSelect<string>, IEnumerable<string>>();
            Add<OmniColorPicker, string>();
            Add<OmniMentionInput, string>();
            Add<OmniRecurrenceEditor, RecurrenceRule>();
            Add<OmniQtyStepper, int>();
            Add<OmniRating, double>();
            Add<OmniSlider, double>();
            Add<OmniRadioGroup<string>, string>();
            Add<OmniSecurityCode, string>();
            Add<OmniTagInput, IEnumerable<string>>();
            Add<OmniPromptInput, string>();
            Add<OmniSignaturePad, string>();
            Add<OmniVirtualKeyboard, string>();
            Add<OmniHtmlEditor, string>();
            var dataFormLookupEditorField = new StrongBox<string>();
            Observe(Render<OmniDataFormLookupEditor<object, string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => dataFormLookupEditorField.Value)
                .Add(c => c.Model, context.Model).Add(c => c.LookupDefinition, Definition)));
        }
    }
}
