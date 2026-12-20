import unittest

from summarize_managed_load import SIZES, compare_validation, summarize


class ManagedLoadTests(unittest.TestCase):
    def setUp(self):
        self.samples = [
            dict(size=size, iteration=i, before=500, mounted=700, immediate=600, after=490,
                 checks=2, live=0, visible=17, renderMs=i or 999, editMs=3,
                 refreshMs=[5, 1, 3, 2, 4], validateMs=6, revalidateMs=4)
            for size in SIZES for i in range(4)
        ]

    def test_summarize_ShuffledSamples_ExcludesWarmupAndKeepsSignedDeltas(self):
        rows = list(summarize(reversed(self.samples)))
        self.assertEqual(rows[0], [50, 2, 6, 4, 200, -10, 2])
        self.assertEqual(rows[-1], [100000, 2, 3, 3, 200, -10, 2])

    def test_summarize_IncompleteOrDuplicateSeries_RejectsRun(self):
        for rows in (self.samples[:-1], self.samples + self.samples[:1]):
            with self.assertRaises(ValueError):
                list(summarize(rows))

    def test_summarize_InvalidGridOrRetention_RejectsRun(self):
        for invalid in (dict(live=1), dict(checks=6), dict(visible=100), dict(refreshMs=[2]),
                        dict(renderMs=-1), dict(editMs=float("nan"))):
            with self.subTest(invalid=invalid), self.assertRaises(ValueError):
                list(summarize([*self.samples[:-1], self.samples[-1] | invalid]))


    def test_compare_validation_PairedControls_ExcludesWarmupAndLongTail(self):
        rows = [dict(size=500, isolated=isolated, rebuilt=0 if isolated else 500, live=0,
                     iteration=i, validateMs=i if isolated else 10, revalidateMs=i * 2)
                for isolated in (True, False) for i in range(8)]
        self.assertEqual(compare_validation(rows), [(10, 2), (4, 4)])
        for invalid in (dict(rebuilt=500), dict(live=1), dict(validateMs=float("nan"))):
            with self.subTest(invalid=invalid), self.assertRaises(ValueError):
                compare_validation([rows[0] | invalid, *rows[1:]])
        with self.assertRaises(ValueError):
            compare_validation(rows[1:])
