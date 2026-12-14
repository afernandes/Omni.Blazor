import subprocess
import sys
import unittest
from pathlib import Path

from overlay_retention import summarize


class OverlayRetentionTests(unittest.TestCase):
    def test_summary_without_site_packages_imports_successfully(self):
        subprocess.run(
            [sys.executable, "-S", "-c", "from overlay_retention import summarize"],
            cwd=Path(__file__).resolve().parent,
            check=True,
        )

    def test_summary_distinguishes_bounded_and_growing_retention(self):
        samples = [dict(cycle=n, tracked=n, alive=int(n > 0), nodes=50, jsEventListeners=10, listeners={}, js_bytes=100 + n)
                   for n in (0, 5, 10)]
        result = summarize(samples, 10)
        self.assertFalse(result["growing"])
        self.assertEqual(10, result["delta"]["js_bytes"])
        samples[-1]["alive"] = 3
        self.assertTrue(summarize(samples, 10)["growing"])

    def test_summary_detects_listener_growth_even_when_other_counts_drop(self):
        samples = [dict(cycle=n, tracked=n, alive=0, nodes=1, jsEventListeners=10, js_bytes=100,
                        listeners={"window.click": n, "document.click": 10 - n})
                   for n in (0, 5, 10)]
        self.assertEqual(["window.click"], summarize(samples, 10)["growing_events"])
        self.assertTrue(summarize(samples, 10)["growing"])
        samples[-1]["listeners"] = samples[1]["listeners"]
        self.assertFalse(summarize(samples, 10)["growing"])

    def test_summary_rejects_missing_or_impossible_observations(self):
        with self.assertRaises(ValueError):
            summarize([], 10)
        for tracked, alive in ((9, 0), (10, -1), (10, 11)):
            with self.subTest(tracked=tracked, alive=alive), self.assertRaises(ValueError):
                summarize([dict(cycle=0, tracked=0, alive=0), dict(cycle=5, tracked=5, alive=0),
                           dict(cycle=10, tracked=tracked, alive=alive)], 10)
