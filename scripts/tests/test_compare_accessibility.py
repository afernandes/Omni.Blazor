from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from compare_accessibility import compare, restore_reference


class AccessibilityComparisonTests(unittest.TestCase):
    def test_compare_lower_total_still_reports_local_regression(self):
        report = {"summary": {"engine": "4"}, "routes": {
            "/": {"components": ["Button"], "before": {"label": 7}, "after": {"label": 4, "contrast": 1}}
        }}
        current = {"/": {"catalog": ["Button"], "engine": "4", "requiresReview": [],
                         "violations": [{"id": "contrast", "count": 2}]}}
        self.assertEqual(["contrast"], compare(restore_reference(report), current)["/"]["increased"])

    def test_compare_missing_or_partial_route_rejects_invalid_baseline(self):
        for current in ({}, {"/": {"error": "Timeout"}}):
            with self.assertRaises(ValueError):
                compare({"/": {}}, current)

    def test_compare_new_violation_preserves_review_queue(self):
        entry = {"catalog": ["Button"], "engine": "4", "violations": [], "requiresReview": ["contrast"]}
        changed = {**entry, "violations": [{"id": "button-name", "count": 2}]}
        result = compare({"/": entry}, {"/": changed})["/"]
        self.assertEqual(["button-name"], result["increased"])
        self.assertEqual({"button-name": 2}, result["after"])
        self.assertEqual(["contrast"], result["review"])
        with self.assertRaises(ValueError):
            compare({"/": entry}, {"/": {**entry, "engine": "5"}})
