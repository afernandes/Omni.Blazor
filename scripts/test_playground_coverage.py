import unittest

from playground_coverage import verify


class CoverageTests(unittest.TestCase):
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
