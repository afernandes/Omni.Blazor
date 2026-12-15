import unittest

from playground_coverage import verify, verify_specialized


class CoverageTests(unittest.TestCase):
    def test_hotkey_limits_both_shortcut_editors_to_choices(self):
        fields = ["Key", "Combo"]
        component = {"name": "OmniHotkey",
                     "parameters": [{"name": key, "kind": "parameter", "type": "string"} for key in fields]}
        actual = {"api": [[key, "parameter"] for key in fields],
                  "controls": [[key, "select-one"] for key in fields]}
        self.assertEqual(2, verify(component, actual)["editors"])
        for index in range(len(fields)):
            actual["controls"][index][1] = "text"
            with self.assertRaises(ValueError):
                verify(component, actual)
            actual["controls"][index][1] = "select-one"

    def test_regex_pattern_requires_a_choice(self):
        component = {"name": "OmniRegexValidator",
                     "parameters": [{"name": "Pattern", "kind": "parameter", "type": "string"}]}
        actual = {"api": [["Pattern", "parameter"]], "controls": [["Pattern", "select-one"]]}
        self.assertEqual(1, verify(component, actual)["editors"])
        actual["controls"] = [["Pattern", "text"]]
        with self.assertRaises(ValueError):
            verify(component, actual)

    def test_card_group_and_callbacks_require_their_own_controls(self):
        verify_specialized("OmniCardGroup", ["template", "collection"])
        verify_specialized("OmniMosaic", ["template", "collection"])
        with self.assertRaises(ValueError):
            verify_specialized("OmniMosaic", ["collection"])
        for name in ("OmniStep", "OmniGlobalSearch", "OmniHotkey", "OmniExitPrompt",
                     "OmniFab", "OmniFabMenu", "OmniFabMenuItem", "OmniSocialButton", "OmniSplitButton",
                     "OmniHero", "OmniCarouselItem", "OmniSignaturePad", "OmniSpeechToText", "OmniSpeechToTextButton",
                     "OmniChat", "OmniFileUpload", "OmniVirtualKeyboard", "OmniOptionCard",
                     "OmniMenuBar", "OmniMenuSeparator", "OmniPanelMenuItem", "OmniPanelMenuSection"):
            verify_specialized(name, ["events"])
            with self.assertRaises(ValueError):
                verify_specialized(name, [])
        with self.assertRaises(ValueError):
            verify_specialized("OmniCardGroup", ["collection"])

    def test_typed_editors_reject_missing_or_duplicate_controls(self):
        for name, controls in (("OmniTreeItem", ["template", "suggestions"]),
                               ("OmniDocumentViewer", ["document", "events"]),
                               ("OmniSuggestionChips", ["suggestions", "events"])):
            verify_specialized(name, controls)
            for invalid in (controls[:1], controls * 2):
                with self.assertRaises(ValueError):
                    verify_specialized(name, invalid)

    def test_specialized_controls_require_both_editors(self):
        for name, controls in (("OmniRangeValidator", ["minimum", "maximum"]),
                               ("OmniChart", ["series", "chart"]), ("OmniVirtualize", ["volume", "template"])):
            verify_specialized(name, controls)
            with self.assertRaises(ValueError):
                verify_specialized(name, controls[:1])

    def test_password_editor_rejects_unmasked_controls(self):
        for name, field in (("OmniSecurityCode", "Value"), ("OmniPassword", "Value"), ("OmniPasswordStrength", "Password")):
            component = {"name": name, "parameters": [{"name": field, "kind": "parameter", "type": "string"}]}
            actual = {"api": [[field, "parameter"]], "controls": [[field, "password"]]}
            self.assertEqual(1, verify(component, actual)["editors"])
            with self.assertRaises(ValueError):
                verify(component, dict(actual, controls=[[field, "text"]]))

    def test_collection_editor_requires_distinct_grid_and_command_contracts(self):
        verify_specialized("OmniDataGridColumn", ["collection"])
        verify_specialized("OmniCommandPalette", ["events", "collection"])
        with self.assertRaises(ValueError):
            verify_specialized("OmniCommandPalette", ["events"])
        with self.assertRaises(ValueError):
            verify_specialized("OmniDataGridColumn", ["collection", "events"])

    def test_filter_and_masonry_require_their_own_editors(self):
        for name, editors in (("OmniMasonry", ["collection", "template"]), ("OmniDataFilter", ["events", "orders"])):
            verify_specialized(name, editors)
            with self.assertRaises(ValueError):
                verify_specialized(name, editors[:1])

    def test_tags_require_both_events_and_suggestions(self):
        verify_specialized("OmniTagInput", ["suggestions", "events"])
        with self.assertRaises(ValueError):
            verify_specialized("OmniTagInput", ["events"])

    def test_specialized_editor_missing_duplicate_or_misplaced_fails(self):
        for name, editor in (("OmniListBox", "events"), ("OmniPivotGrid", "orders"), ("OmniSparkline", "series")):
            verify_specialized(name, [editor])
            for actual in ([], [editor, editor], ["unknown"]):
                with self.assertRaises(ValueError):
                    verify_specialized(name, actual)

    def test_verify_detects_missing_duplicate_and_mistyped_controls(self):
        component = {"name": "Example", "parameters": [
            {"kind": "parameter", "name": "Value", "type": "decimal?"},
            {"kind": "parameter", "name": "Mode", "type": "Mode", "enumValues": []},
            {"kind": "event", "name": "Changed", "type": "EventCallback"},
        ]}
        rendered = {"api": [[p["name"], p["kind"]] for p in component["parameters"]],
                    "controls": [["Mode", "select-one"], ["Value", "number"]]}
        self.assertEqual({"members": 3, "editors": 2, "code": 1}, verify(component, rendered))
        for controls in ([], rendered["controls"] * 2, [["Mode", "select-one"], ["Value", "text"]]):
            with self.assertRaises(ValueError):
                verify(component, dict(rendered, controls=controls))
        with self.assertRaises(ValueError):
            verify(component, dict(rendered, api=rendered["api"][:-1]))
