from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from compare_accessibility import compare


class AccessibilityComparisonTests(unittest.TestCase):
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
