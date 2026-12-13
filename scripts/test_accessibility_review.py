import unittest

from accessibility_review import matrix
from review_showcase_accessibility import regressions


class ReviewTests(unittest.TestCase):
    def test_reflow_catches_rtl_overflow_and_labels(self):
        layouts = {key: dict(overflow=0, genericNames=0, multipleLabels=0)
                   for key in ("ltr-320", "rtl-320", "ltr-640")}
        report = {"/demo": dict(layouts=layouts)}
        self.assertEqual([], regressions(report))
        layouts["rtl-320"]["overflow"] = 9999
        layouts["ltr-640"]["multipleLabels"] = 1
        layouts["ltr-320"]["genericNames"] = 1
        self.assertEqual(3, len(regressions(report)))
        del layouts["rtl-320"]
        with self.assertRaises(ValueError):
            regressions(report)

    def test_review_keeps_rule_without_a_node_and_rejects_truncation(self):
        rule = dict(id="color-contrast", count=0, observations=[])
        scan = {"/demo": dict(catalog=["A"], violations=[], requiresReview=[rule["id"]],
                              reviewEvidence=[rule])}
        self.assertEqual("pending", matrix(scan, {})[0]["manual"])
        rule.update(count=2, observations=[{"tag": "text"}])
        with self.assertRaises(ValueError):
            matrix(scan, {})
        rule["observations"].append({"tag": "kbd"})
        self.assertEqual(2, len(matrix(scan, {})[0]["review"][0]["observations"]))

    def test_manual_verification_is_not_inferred_from_axe(self):
        scan = {"/demo": dict(catalog=["A", "B"], violations=[], requiresReview=["target-size"],
                              reviewEvidence=[dict(id="target-size", count=1, targets=[["button"]])])}
        result = matrix(scan, {"/demo": {"review": ["color-contrast"]}})
        self.assertEqual(["A", "B"], [r["component"] for r in result])
        self.assertEqual("pending", result[0]["manual"])
        self.assertEqual(["color-contrast"], result[0]["resolved"])
        self.assertEqual("passed", result[1]["automatic"])
        with self.assertRaises(ValueError):
            matrix(scan, {"/missing": {}})
        scan["/demo"]["reviewEvidence"] = []
        with self.assertRaises(ValueError):
            matrix(scan, {})
