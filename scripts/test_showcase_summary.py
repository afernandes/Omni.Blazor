import unittest

from showcase_summary import dynamic_states, preview_backlog, regressions, summarize, verify_touch


class SummaryTests(unittest.TestCase):
    def test_backlog_tracks_identity_even_when_total_is_unchanged(self):
        components = [dict(name=name, category="Inputs", showcaseRoute="/shared") for name in ("A", "B", "C")]
        result = preview_backlog(components, {"B": {}}, {"A": {}})
        self.assertEqual(["B"], result["addedSince107"])
        self.assertEqual(["A"], result["lostSince107"])
        self.assertEqual({"Inputs": {"A": "/shared", "C": "/shared"}}, result["byCategory"])
        for invalid in (components * 2, [dict(components[0], showcaseRoute="//external")]):
            with self.assertRaises(ValueError):
                preview_backlog(invalid, {}, {})

    def test_touch_requires_every_route_and_a_clean_report(self):
        clean = {"violations": []}
        self.assertEqual(["/a"], verify_touch({"/a": clean}, ["/a"]))
        for report in ({}, {"/b": clean}, {"/a": {}}, {"/a": dict(clean, error="Timeout")},
                       {"/a": {"violations": ["scrollable-region-focusable"]}}):
            with self.assertRaises(ValueError):
                verify_touch(report, ["/a"])

    def test_dynamic_reports_require_states_without_violations(self):
        self.assertEqual(["expanded"], dynamic_states({"expanded": []}))
        for invalid in ({}, {"expanded": ["label"]}, {"expanded": None}):
            with self.assertRaises(ValueError):
                dynamic_states(invalid)

    def test_summary_replaced_preview_or_missing_editor_fails(self):
        coverage = {"A": {"members": 2, "editors": 1, "specialized": ["events"]}}
        report = {"/a": {"requiresReview": ["color-contrast"], "violations": []}}
        valid = summarize({"A", "B"}, coverage, {"A"}, report, report, report)
        valid["states"] = ["expanded"]
        self.assertEqual(1, valid["onDemand"])
        self.assertEqual([], regressions(valid, valid, coverage, coverage))
        for changed in ({"B": coverage["A"]}, {"A": {"editors": 0}}):
            self.assertTrue(regressions(valid, valid, changed, coverage))
        for change in (dict(examples=[]), dict(states=[]), dict(specialized={}), dict(reviewedRoutes=[]), dict(requiresReview={"/b": ["label"]}),
                       dict(requiresReview={"/a": ["label"]}),
                       dict(automaticEditors=0), dict(routes=0), dict(reflow=0)):
            self.assertTrue(regressions(valid, dict(valid, **change), coverage, coverage))
        for error in ({"violations": ["label"]}, {"error": "Timeout"}):
            with self.assertRaises(ValueError):
                summarize({"A"}, coverage, {"A"}, {"/a": error}, report, report)
