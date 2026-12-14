using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class MentionInputExample
{
    private string _message = "";
    private static readonly MentionItem[] People = [new("ana", "Ana"), new("bruno", "Bruno")];

    private static ValueTask<OmniItemsPage<MentionItem>> SuggestPeopleAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var matches = People.Where(item => item.Label.Contains(request.Search ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
        return ValueTask.FromResult(new OmniItemsPage<MentionItem>(matches.Skip(request.Skip).Take(request.Take).ToArray(), matches.Length));
    }
}
