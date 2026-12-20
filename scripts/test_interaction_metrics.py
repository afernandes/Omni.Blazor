import unittest
import xml.etree.ElementTree as ET

from check_interaction_metrics import check, compare_latency, pointer_metrics, summarize


class InteractionMetricsTests(unittest.TestCase):
    def setUp(self):
        self.root = ET.fromstring("""
            <TestRun xmlns="urn:trx"><Results>
              <UnitTestResult outcome="Passed"
                  testName="Demo.InteractionMetricsBrowserTests.Open_KeyboardAfterWarmup_Example">
                <Output><StdOut>
                  metrics before heap={"usedSize":100} dom={"nodes":20,"jsEventListeners":3}
                  metrics uplinkMs=0 settle=False
                  metrics after heap={"usedSize":90} dom={"nodes":21,"jsEventListeners":3}
                  metrics dom samples=30 p50=1,20 p95=5,30 ms
                  metrics position samples=30 p50=2.00 p95=6.00 ms
                  metrics frame samples=30 p50=9.00 p95=12.00 ms
                </StdOut></Output>
              </UnitTestResult>
            </Results></TestRun>""")

    def test_summarize_mixed_locales_preserves_percentiles_and_growth(self):
        report = summarize(self.root)
        check(report)
        self.assertEqual(5.3, report["milliseconds"]["dom"]["p95"])
        self.assertEqual({"nodes": 1, "jsEventListeners": 0, "heapBytes": -10}, report["growth"])

    def test_summarize_incomplete_or_inconsistent_run_rejects_sample(self):
        output = self.root.find(".//{*}StdOut")
        original = output.text
        for old, new in (("samples=30", "samples=29"), ("uplinkMs=0", "uplinkMs=20"),
                         ("9.00", "1.00"), ("12.00", "8.00")):
            with self.subTest(new=new), self.assertRaises(ValueError):
                output.text = original.replace(old, new)
                summarize(self.root)

    def test_compare_latency_host_specific_threshold_warns_only_above_limit(self):
        report = summarize(self.root)
        for host, limit in (("server", 90.2), ("wasm", 65.4)):
            report["milliseconds"]["frame"]["p95"] = limit
            self.assertFalse(compare_latency(report, host)["exceeded"])
            report["milliseconds"]["frame"]["p95"] += 0.01
            self.assertTrue(compare_latency(report, host)["exceeded"])

    def test_pointer_results_distinguish_panels_and_reject_missing_or_duplicate_cases(self):
        panels = ("autocomplete-panel", "multiselect-popover", "entity-picker-panel")
        for panel in panels:
            result = ET.SubElement(self.root, "{urn:trx}UnitTestResult", outcome="Passed",
                                   testName="Demo.InteractionMetricsBrowserTests.Open_PointerAfterWarmup_Example")
            result.text = f"metrics .omni-{panel} samples=10 p50=7,20 p95=12.30 ms"
        self.assertEqual(7.2, pointer_metrics(self.root)["entity-picker-panel"]["p50"])
        original = result.text
        for invalid in (original.replace("10", "9"), original.replace("12.30", "1.5"),
                        original.replace("entity-picker-panel", "autocomplete-panel")):
            result.text = invalid
            with self.assertRaises(ValueError):
                pointer_metrics(self.root)
        self.root.remove(result)
        with self.assertRaisesRegex(ValueError, "entity-picker-panel"):
            pointer_metrics(self.root)

    def test_check_sustained_growth_rejects_at_threshold(self):
        for key in ("nodes", "jsEventListeners"):
            report = summarize(self.root)
            report["growth"][key] = 29
            check(report)
            report["growth"][key] = 30
            with self.assertRaisesRegex(ValueError, key):
                check(report)

    def test_compare_latency_pointer_series_per_host_and_panel(self):
        for host, panel, threshold in (("server", "autocomplete-panel", 95.8),
                                       ("wasm", "multiselect-popover", 29.6),
                                       ("wasm", "entity-picker-panel", 30.0)):
            with self.subTest(host=host, panel=panel):
                data = {"pointerMilliseconds": {panel: {"p95": threshold}}}
                limit = compare_latency(data, host, panel)
                self.assertEqual(3, limit["runs"])
                self.assertEqual(threshold, limit["warningMs"])
                self.assertFalse(limit["exceeded"])
                data["pointerMilliseconds"][panel]["p95"] += 0.01
                self.assertTrue(compare_latency(data, host, panel)["exceeded"])
