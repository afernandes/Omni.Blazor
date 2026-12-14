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

    def test_supplemental_probe_requires_both_themes_and_never_replaces_axe_targets(self):
        report = {"violations": [], "incomplete": [{"rule": "color-contrast", "count": 0}],
                  "samples": [], "supplementalSelector": ".omni-scheduler-nav-title"}
        self.assertTrue(failed(report))
        report["samples"].append({"light": {"passed": True}, "dark": {"passed": False}})
        self.assertTrue(failed(report))
        report["samples"][0]["dark"]["passed"] = True
        self.assertFalse(failed(report))
        report["incomplete"][0]["count"] = 1
        self.assertTrue(failed(report))
