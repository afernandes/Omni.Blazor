import unittest

from performance_summary import summarize


class SummaryTests(unittest.TestCase):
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
