using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class InputValidationStateTests : TestContextBase
{
    [Fact]
    public void Validation_ChangesInEditContext_UpdatesFocusableControls()
    {
        Check<OmniTreeSelect<int>, IEnumerable<int>>("[role=tree]", []);
        Check<OmniTextBox, string>("input", "");
        Check<OmniPassword, string>("input", "");
        Check<OmniTextArea, string>("textarea", "");
        Check<OmniNumeric<int>, int>("input", 0);
        Check<OmniSelect<string>, string>("[role=combobox]", "");
        Check<OmniAutoComplete<string>, string>("[role=combobox]", "");
        Check<OmniDatePicker<DateOnly?>, DateOnly?>("input", null);
        Check<OmniCheckBox, bool>("input", false);
        Check<OmniSwitch, bool>("input", false);
        Check<OmniListBox<string>, string>("[role=listbox]", "");
        Check<OmniMultiListBox<string>, IEnumerable<string>>("[role=listbox]", []);
        Check<OmniMultiSelect<string>, IEnumerable<string>>("[role=combobox]", []);
    }

    private void Check<TComponent, TValue>(string selector, TValue value)
        where TComponent : FormComponent<TValue>
    {
        Expression<Func<TValue?>> expression = () => value;
        var field = FieldIdentifier.Create(expression);
        var context = new EditContext(field.Model);
        var messages = new ValidationMessageStore(context);
        var cut = Render<TComponent>(p => p
            .AddCascadingValue(context)
            .Add(c => c.Required, true)
            .Add(c => c.ValueExpression, expression)
            .Add(c => c.Value, value));

        Assert.Equal("true", cut.Find(selector).GetAttribute("aria-required"));
        Assert.Null(cut.Find(selector).GetAttribute("aria-invalid"));
        messages.Add(field, "Obrigatório");
        context.NotifyValidationStateChanged();
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find(selector).GetAttribute("aria-invalid")));
        messages.Clear(field);
        context.NotifyValidationStateChanged();
        cut.WaitForAssertion(() => Assert.Null(cut.Find(selector).GetAttribute("aria-invalid")));
    }
}
