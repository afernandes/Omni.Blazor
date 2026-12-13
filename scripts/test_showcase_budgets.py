import unittest

from showcase_budgets import evaluate


class ShowcaseBudgetTests(unittest.TestCase):
    def test_evaluate_managed_growth_and_slow_navigations_are_independent(self):
        samples = [dict(managed_bytes=100 + index, managed_allocated=100 * index,
                        js_bytes=2, nodes=3, jsEventListeners=4, datagrid_ms=40, tabs_ms=20)
                   for index in range(10)]
        limits = dict(managed_bytes=5, js_bytes=0, nodes=0, jsEventListeners=0,
                      allocated_per_cycle=100, datagrid_ms=40, tabs_ms=20)
        self.assertEqual([], evaluate(samples, limits)[1])
        for sample in samples[-5:]:
            sample["managed_bytes"] += 1
        samples[-1]["tabs_ms"] = 21
        self.assertEqual(["managed_bytes", "tabs_ms"], evaluate(samples, limits)[1])
        with self.assertRaises(ValueError):
            evaluate(samples[:9], limits)
        with self.assertRaises(ValueError):
            evaluate(samples, {})
