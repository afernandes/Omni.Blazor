namespace Omni.Blazor.Components;

public partial class OmniTabItem
{
    protected override void OnInitialized()
    {
        Parent?.Register(this);
        RegisterParameter<(string, string?)>(nameof(Title))
            .WithParameter(() => (Title, Icon))
            .WithChangeHandler(change =>
            {
                if (change.LastValue != change.Value) Parent?.RefreshHeader();
            })
            .Attach();
    }
}
