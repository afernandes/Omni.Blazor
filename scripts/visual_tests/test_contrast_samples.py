import sys
import unittest
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from contrast_samples import sample
from check_text_contrast import measure_colors


class ContrastTests(unittest.TestCase):
    def test_opaque_ink_excludes_antialiasing_and_rejects_unmeasurable_regions(self):
        white = Image.new("RGB", (3, 3), "white")
        edge = Image.new("RGB", (3, 3), "#aaaaaa")
        self.assertEqual(21, measure_colors([0, 0, 0, 255], edge, white)["ratio"])
        self.assertFalse(measure_colors([170, 170, 170, 255], edge, white)["passed"])
        with self.assertRaises(ValueError):
            measure_colors([0, 0, 0, 100], edge, white)
        with self.assertRaises(ValueError):
            measure_colors([0, 0, 0, 255], white, white)

    def test_sample_both_directions_and_unmeasurable_images(self):
        black = Image.new("RGB", (2, 2), "black")
        white = Image.new("RGB", (2, 2), "white")
        self.assertEqual(21, sample(white, black))
        self.assertEqual(21, sample(black, white))
        self.assertIsNone(sample(white, white))
        self.assertIsNone(sample(white, black.resize((3, 3))))
