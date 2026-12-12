import copy
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from check_contracts import compare, contract


class ContractTests(unittest.TestCase):
    def setUp(self):
        self.component = {"name": "Field", "parameters": [
            {"name": "Text", "kind": "parameter", "type": "string", "default": "old"},
            {"name": "Change", "kind": "event", "type": "EventCallback<string>"},
        ]}
        self.index = "- `--omni-fg`"
        self.theme = "  --omni-fg: #fff;"
        self.old = self.snapshot()

    def snapshot(self):
        return contract({"components": [copy.deepcopy(self.component)]}, self.index, self.theme)

    def test_compare_removed_parameter_reports_member(self):
        self.component["parameters"].pop(0)
        self.assertEqual(["Field.Text"], compare(self.old, self.snapshot())["removed"])

    def test_compare_removed_overload_preserves_other_signatures(self):
        api = {"name": "Builder", "kind": "class", "members": [
            {"kind": "method", "signature": f"Builder Add({t} value)"} for t in ("int", "string")
        ]}
        manifest = {"components": [], "configurationApis": [api]}
        before = contract(manifest, "", "")
        api["members"].pop()
        delta = compare(before, contract(manifest, "", ""))
        self.assertEqual(["configuration:Builder.Builder Add(string value)"], delta["removed"])
        self.assertFalse(delta["changed"])

    def test_compare_changed_default_reports_old_and_new(self):
        self.component["parameters"][0]["default"] = "new"
        delta = compare(self.old, self.snapshot())["changed"]["Field.Text"]
        self.assertEqual(("old", "new"), (delta["before"]["default"], delta["after"]["default"]))

    def test_compare_event_type_changed_reports_event(self):
        self.component["parameters"][1]["type"] = "EventCallback<int>"
        self.assertIn("Field.Change", compare(self.old, self.snapshot())["changed"])

    def test_compare_token_value_or_removal_reports_token(self):
        self.theme = "  --omni-fg: #000;"
        self.assertIn("--omni-fg", compare(self.old, self.snapshot())["changed"])
        self.index = ""
        self.assertEqual(["--omni-fg"], compare(self.old, self.snapshot())["removed"])

    def test_compare_documentation_only_preserves_contract(self):
        self.component["parameters"][0]["summary"] = "Revised."
        self.assertFalse(any(compare(self.old, self.snapshot()).values()))
