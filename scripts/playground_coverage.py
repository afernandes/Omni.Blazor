"""Compare the rendered property editor with the versioned component manifest."""


def expected_control(prop):
    if prop["kind"] != "parameter":
        return None
    name = prop["type"].rstrip("?")
    if name == "bool":
        return "checkbox"
    if "enumValues" in prop:
        return "select-one"
    if name == "string":
        return "text"
    return "number" if name in ("int", "double", "decimal") else None


def verify(component, actual):
    api = sorted([p["name"], p["kind"]] for p in component["parameters"])
    controls = sorted([p["name"], kind] for p in component["parameters"] if (kind := expected_control(p)))
    sensitive = {"OmniSecurityCode": "Value", "OmniPassword": "Value", "OmniPasswordStrength": "Password"}.get(component["name"])
    for pair in controls:
        if component["name"] == "OmniHotkey" and pair[0] in ("Key", "Combo"):
            pair[1] = "select-one"
        if component["name"] == "OmniRegexValidator" and pair[0] == "Pattern":
            pair[1] = "select-one"
        if pair[0] == sensitive:
            pair[1] = "password"
    if sorted(actual["api"]) != api or sorted(actual["controls"]) != controls:
        raise ValueError(f"Catalog/editor mismatch for {component['name']}")
    return {"members": len(api), "editors": len(controls), "code": len(api) - len(controls)}


def verify_specialized(name, editors):
    expected = {
        "OmniRangeValidator": ["maximum", "minimum"],
        "OmniSuggestionChips": ["events", "suggestions"],
        "OmniDocumentViewer": ["document", "events"],
        "OmniDataGridColumn": ["collection"],
        "OmniCommandPalette": ["collection", "events"],
        "OmniTreeItem": ["suggestions", "template"],
        "OmniSparkline": ["series"],
        "OmniVirtualize": ["template", "volume"],
        "OmniChart": ["chart", "series"],
        "OmniTagInput": ["events", "suggestions"],
        "OmniPivotGrid": ["orders"],
        "OmniDataFilter": ["events", "orders"],
        "OmniMosaic": ["collection", "template"],
        "OmniCardGroup": ["collection", "template"],
        "OmniMasonry": ["collection", "template"],
        **{control: ["events"] for control in (
            "OmniFab", "OmniFabMenu", "OmniFabMenuItem", "OmniSocialButton", "OmniSplitButton",
            "OmniStep", "OmniGlobalSearch", "OmniHotkey", "OmniExitPrompt",
            "OmniSignaturePad", "OmniSpeechToText", "OmniSpeechToTextButton",
            "OmniFileUpload", "OmniVirtualKeyboard", "OmniChat", "OmniOptionCard",
            "OmniMenuBar", "OmniPanelMenuSection", "OmniPanelMenuItem", "OmniMenuSeparator",
            "OmniPickList", "OmniPromptInput", "OmniMenuBarItem", "OmniBottomSheet", "OmniMenuItem", "OmniToolBar", "OmniPanelMenu",
            "OmniSpreadsheet", "OmniThinkingBlock", "OmniStepper", "OmniCarousel", "OmniCarouselItem", "OmniHero", "OmniOverlay",
            "OmniTabs", "OmniPopover", "OmniSegmentedControl", "OmniGantt", "OmniKanban",
            "OmniCheckBoxList", "OmniButton", "OmniListBox", "OmniMultiListBox", "OmniRadioGroup",
            "OmniAutoComplete", "OmniEntityPicker", "OmniSelect", "OmniMultiSelect",
        )},
    }
    if sorted(editors) != expected.get(name, []):
        raise ValueError(f"Specialized editor mismatch for {name}")


def inspect_editor(scope, component):
    actual = scope.evaluate("""element => {
        const panel = element.closest('[data-testid="catalog-playground"]');
        return {
            specialized: [...panel.querySelectorAll('[data-editor]')].map(el => el.dataset.editor),
            api: [...panel.querySelectorAll('[data-api]')].map(el => [el.dataset.api, el.dataset.kind]),
            controls: [...panel.querySelectorAll('[data-parameter]')].map(el =>
                [el.dataset.parameter, el.querySelector("select,input")?.type])
        };
    }""")
    verify_specialized(component["name"], actual["specialized"])
    return {**verify(component, actual), "specialized": actual["specialized"]}
