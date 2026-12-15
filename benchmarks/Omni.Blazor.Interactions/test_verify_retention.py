import json
import unittest

from verify_retention import verify


class RetentionTests(unittest.TestCase):
    def setUp(self):
        self.start = dict(cycles=2, bytes=900, tracked=6, previous=0, alive=1)
        self.end = dict(cycles=27, bytes=1000, tracked=76, previous=0, alive=0)

    def check(self):
        return verify([
            "Circuits opened=1 connected=2 closed=1 disposed=1",
            json.dumps(dict(heap=[self.start, self.end], elapsedMs=25000)),
        ], 25, 1, 1000)

    def test_Verify_TransientReference_CountsOnce(self):
        self.assertEqual(self.check()["references"], 81)

    def test_Verify_PreviousStillAlive_Fails(self):
        self.end.update(previous=1, alive=1)
        with self.assertRaisesRegex(ValueError, "Retention"):
            self.check()

    def test_Verify_FinalSurvivor_Fails(self):
        self.end.update(alive=1)
        with self.assertRaisesRegex(ValueError, "Unreleased"):
            self.check()

    def test_Verify_MissingReference_Fails(self):
        self.end.update(tracked=75)
        with self.assertRaisesRegex(ValueError, "Incomplete tracking"):
            self.check()

    def test_Verify_MissingCheckpoint_Fails(self):
        self.end.update(cycles=26)
        with self.assertRaisesRegex(ValueError, "Missing collection"):
            self.check()


if __name__ == "__main__":
    unittest.main()
