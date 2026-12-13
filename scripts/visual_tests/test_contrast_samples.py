import sys
import unittest
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from contrast_samples import sample


class ContrastTests(unittest.TestCase):
    def test_sample_both_directions_and_unmeasurable_images(self):
        black = Image.new("RGB", (2, 2), "black")
        white = Image.new("RGB", (2, 2), "white")
        self.assertEqual(21, sample(white, black))
        self.assertEqual(21, sample(black, white))
        self.assertIsNone(sample(white, white))
        self.assertIsNone(sample(white, black.resize((3, 3))))
