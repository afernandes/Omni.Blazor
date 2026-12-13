import unittest

from performance_summary import summarize, summarize_playground


class SummaryTests(unittest.TestCase):
    def test_peak_includes_transient_growth_and_excludes_warmup(self):
        rows = [dict(cycle=n, toggle_ms=4) for n in range(1, 301)]
        for row in rows[24::25]:
            row.update(documents=1, nodes=9, jsEventListeners=2, js_bytes=80)
        rows[149]["js_bytes"] = 200
        run = dict(chromium="test", warmup={"js_bytes": 500}, samples=rows)
        report = summarize(run, 300)
        self.assertEqual(12, report["observations"])
        self.assertEqual(200, report["peak"]["js_bytes"])
        self.assertEqual(0, report["delta"]["js_bytes"])
        rows[149]["nodes"] = -1
        with self.assertRaises(ValueError):
            summarize(run, 300)

    def test_playground_tracks_rendering_and_rejects_decreasing_allocations(self):
        run = dict(chromium="test", samples=[
            dict(cycle=n, Gantt_ms=n, Kanban_ms=n, Virtualize_ms=n, TagInput_ms=n, LayoutDuration_ms=n,
                 RecalcStyleDuration_ms=n, ScriptDuration_ms=n, documents=1, nodes=10,
                 jsEventListeners=2, js_bytes=n, managed_bytes=n * 2, managed_allocated=n * 100)
            for n in range(1, 11)])
        result = summarize_playground(run, 10)
        self.assertEqual(100, result["allocated_per_cycle"])
        self.assertEqual(10, result["delta"]["managed_bytes"])
        run["samples"][-1]["managed_allocated"] = 900
        self.assertEqual(8, summarize_playground(run, 10)["allocation_increments"])
        for sample in run["samples"]:
            sample["managed_allocated"] = 500
        self.assertIsNone(summarize_playground(run, 10)["allocated_per_cycle"])
        run["samples"][-1]["managed_allocated"] = 400
        with self.assertRaises(ValueError):
            summarize_playground(run, 10)

    def test_summarize_warm_samples_excludes_warmup(self):
        run = dict(chromium="local", warmup={"query_ms": 1500}, samples=[
            dict(cycle=n, query_ms=n, documents=1, nodes=10, jsEventListeners=2, js_bytes=n)
            for n in range(1, 101)])
        result = summarize(run, 100)
        self.assertEqual({"p50": 50, "p95": 95, "p99": 99}, result["timings"]["query_ms"])
        self.assertEqual(95, result["delta"]["js_bytes"])
        run["samples"][10]["cycle"] = 1
        with self.assertRaises(ValueError):
            summarize(run, 100)
