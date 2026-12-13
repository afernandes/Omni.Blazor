import unittest

from accessibility_review import matrix


class ReviewTests(unittest.TestCase):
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
