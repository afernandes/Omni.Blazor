using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public partial class MentionInputPage
{
    private string _text = "";
    private IReadOnlyList<MentionSelection> _mentions = [];
    private static readonly MentionItem[] People = [new("user-ana", "Ana"), new("user-bruno", "Bruno"), new("user-carla", "Carla")];
    private static ValueTask<OmniItemsPage<MentionItem>> SuggestAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var matches = People.Where(person => person.Label.Contains(request.Search ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
        return ValueTask.FromResult(new OmniItemsPage<MentionItem>(matches.Skip(request.Skip).Take(request.Take).ToArray(), matches.Length));
    }
}
