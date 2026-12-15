using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private static readonly GlobalSearchResult[] Destinations =
    [
        new("shortcuts", "Atalhos de teclado") { Icon = "keyboard", Url = "showcase/hotkeys" },
        new("steps", "Etapas do pedido") { Icon = "list", Url = "showcase/stepper" },
        new("exit", "Aviso de saída") { Icon = "alert-triangle", Url = "showcase/exit-prompt" }
    ];

    private int _orderStep;
    private bool _modified;
    private (bool, bool) ShortcutOptions => (Flag("PreventDefault"), Flag("StopPropagation"));
    private Modifier ShortcutModifiers => Choice("Modifiers", Modifier.None);
    private string Shortcut => OptionalText("Combo") ??
        (ShortcutModifiers == Modifier.None ? Get("Key") : $"{ShortcutModifiers}+{Get("Key")}");

    private void OrderStepChanged(int index)
    {
        _orderStep = index;
        RecordEvent($"Etapa {index + 1} de 2");
    }

    private void SearchQueryChanged(string? query) => _values["Query"] = query ?? "";
    private void DestinationSelected(GlobalSearchResult result) => RecordEvent($"Resultado · {result.Title}");
    private void ShortcutPressed(KeyboardEventArgs args) => RecordEvent($"OnPressed · {args.Key}");

    private void ToggleModified()
    {
        _modified = !_modified;
        RecordEvent(_modified ? "Alterações pendentes" : "Alterações salvas");
    }

    private void GoToSteps() => Navigation.NavigateTo("showcase/stepper");

    private void ResetNavigation()
    {
        _orderStep = 0;
        _modified = false;
        switch (_name)
        {
            case "OmniStep":
                _values["Title"] = "Entrega";
                _values["Description"] = "Endereço e horário";
                _values["Icon"] = "truck";
                _content = "Confira o endereço de entrega.";
                break;
            case "OmniGlobalSearch":
                _values["AriaLabel"] = "Pesquisar destinos";
                _values["Placeholder"] = "Busque atalhos, etapas ou aviso";
                _values["ClearText"] = "Limpar busca";
                _values["EmptyText"] = "Nenhum destino encontrado";
                _values["HintText"] = "Digite ao menos duas letras";
                _values["ErrorText"] = "Falha na busca";
                _values["LoadingText"] = "Pesquisando";
                _values["NavigateOnSelect"] = "false";
                _values["Debounce"] = "150";
                _values["MaxResults"] = "3";
                _values["MinQueryLength"] = "2";
                break;
            case "OmniHotkey":
                _values["Key"] = "F8";
                _values["Modifiers"] = "Shift";
                _values["PreventDefault"] = "true";
                break;
            case "OmniExitPrompt":
                _values["Title"] = "Sair da prévia?";
                _values["Text"] = "Há alterações simuladas. Deseja sair?";
                _values["ConfirmText"] = "Sair da prévia";
                _values["CancelText"] = "Continuar editando";
                break;
        }
    }
}
