import unittest

from benchmark_overlay import check_regression


class OverlayBenchmarkTests(unittest.TestCase):
    def setUp(self):
        self.rows = [[engine, pair, version, 0, 100]
                     for engine in ("webkit", "chromium", "firefox")
                     for pair in range(1, 7)
                     for version in ("OV06", "OV12")]

    def test_check_regression_single_outlier_and_instrumentation_are_ignored(self):
        self.rows[1][-1] = 500
        check_regression(self.rows + [["webkit", 1, "OV12", 1, 700]])

    def test_check_regression_persistent_slowdown_in_one_engine_is_rejected(self):
        for row in self.rows[1:9:2]:
            row[-1] = 116
        with self.assertRaisesRegex(ValueError, "webkit"):
            check_regression(self.rows)

    def test_check_regression_corrupt_or_missing_pair_is_rejected(self):
        for rows in (self.rows[:-1], self.rows + [self.rows[0]]):
            with self.assertRaises(ValueError):
                check_regression(rows)
