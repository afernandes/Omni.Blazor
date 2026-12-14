using System.Globalization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private const string OrderSelector = "#playground-orders";
    private bool _itemMenuOpen;

    private string? OptionalText(string key) => string.IsNullOrWhiteSpace(Get(key)) ? null : Get(key);
    private string ActionTitle => OptionalText("Title") ?? OptionalText("Text") ?? "Ações";
    private string ActionLabel => OptionalText("AriaLabel") ?? OptionalText("Text") ?? ActionTitle;
    private FabPosition ActionPosition => Choice("Position", FabPosition.BottomRight);
    private ComponentSize ActionSize => Choice("Size", ComponentSize.Lg);
    private ButtonVariant ActionVariant => Choice("Variant", ButtonVariant.Primary);
    private SocialProvider Provider => Choice("Provider", SocialProvider.Google);
    private double ScrollPixels => ScrollThreshold("ShowAfterPx", 200, 10000);
    private double? ScrollFraction => OptionalText("ShowAfterPercent") is null
        ? null
        : ScrollThreshold("ShowAfterPercent", 0, 1);

    private double ScrollThreshold(string key, double fallback, double maximum) =>
        double.TryParse(Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
            ? Math.Clamp(value, 0, maximum)
            : fallback;

    private void SocialClicked() => RecordEvent($"OnClick · {Provider}");

    private void ItemMenuToggled(bool open)
    {
        _itemMenuOpen = open;
        RecordEvent(open ? "Menu aberto" : "Menu fechado");
    }

    private void ResetButtons()
    {
        _itemMenuOpen = false;
        switch (_name)
        {
            case "OmniFab":
                _values["Title"] = "";
                _values["Text"] = "Novo pedido";
                _values["Icon"] = "plus";
                _values["Position"] = nameof(FabPosition.BottomRight);
                break;
            case "OmniFabMenu":
                _values["Icon"] = "plus";
                _values["OpenIcon"] = "x";
                _values["Title"] = "Ações do pedido";
                _values["OpenTitle"] = "Fechar ações";
                _values["Position"] = nameof(FabPosition.Static);
                break;
            case "OmniFabMenuItem":
                _values["Title"] = "";
                _values["Text"] = "Pedidos";
                _values["Icon"] = "package";
                _itemMenuOpen = true;
                break;
            case "OmniScrollToTopButton":
                _values["Title"] = "Voltar ao topo";
                _values["Icon"] = "arrow-up";
                _values["ScrollContainerSelector"] = OrderSelector;
                _values["ShowAfterPx"] = "200";
                _values["ShowProgress"] = "true";
                break;
            case "OmniSocialButton":
                _values["Provider"] = nameof(SocialProvider.Google);
                _values["Text"] = "";
                break;
            case "OmniSplitButton":
                _values["Text"] = "Salvar";
                _values["Icon"] = "save";
                _values["MenuAriaLabel"] = "Mais ações";
                _values["LoadingText"] = "Salvando";
                break;
        }
    }
}
