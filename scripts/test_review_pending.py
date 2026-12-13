import unittest

from review_pending import failed


class PendingReviewTests(unittest.TestCase):
    def test_review_missing_or_insufficient_sample_fails(self):
        valid = {"passed": True}
        report = {"violations": [], "incomplete": [{"rule": "color-contrast", "count": 1}],
                  "samples": [{"light": valid, "dark": valid}]}
        self.assertFalse(failed(report))
        self.assertTrue(failed(dict(report, samples=[])))
        for result in ({"unresolved": "transparent"}, {"passed": False}):
            self.assertTrue(failed(dict(report, samples=[{"light": valid, "dark": result}])))
        self.assertTrue(failed(dict(report, violations=["color-contrast"])))
        self.assertTrue(failed(dict(report, headersLinked=False)))
