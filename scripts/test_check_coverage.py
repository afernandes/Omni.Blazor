import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


class CoverageTests(unittest.TestCase):
    def test_different_source_roots_resolve_to_same_file(self):
        with tempfile.TemporaryDirectory() as directory:
            for index, (source, filename, hits) in enumerate((("/repo/src", "Lib/a.cs", 1), ("/repo", "src/Lib/a.cs", 0))):
                target = Path(directory) / str(index)
                target.mkdir()
                (target / "coverage.cobertura.xml").write_text(
                    f'<coverage><sources><source>{source}</source></sources><packages><package name="Lib"><classes><class filename="{filename}">'
                    f'<lines><line number="1" hits="{hits}"/></lines></class></classes></package></packages></coverage>', encoding="utf-8")
            result = subprocess.run([sys.executable, str(Path(__file__).with_name("check_coverage.py")), "100", directory, "Lib"], capture_output=True, text=True)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            self.assertIn("(1/1)", result.stdout)

    def test_complementary_reports_merge_lines_without_double_counting_methods(self):
        with tempfile.TemporaryDirectory() as directory:
            for index, hits in enumerate(((1, 0), (0, 1))):
                target = Path(directory) / str(index)
                target.mkdir()
                (target / "coverage.cobertura.xml").write_text(
                    '<coverage><packages><package name="Lib"><classes><class filename="src/a.cs">'
                    f'<lines><line number="1" hits="{hits[0]}"/><line number="2" hits="{hits[1]}"/></lines>'
                    '<methods><method><lines><line number="1" hits="0"/></lines></method></methods>'
                    '</class></classes></package></packages></coverage>', encoding="utf-8")
            result = subprocess.run([sys.executable, str(Path(__file__).with_name("check_coverage.py")), "100", directory, "Lib"], capture_output=True, text=True)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            self.assertIn("(2/2)", result.stdout)

    def test_missing_assembly_fails(self):
        with tempfile.TemporaryDirectory() as directory:
            (Path(directory) / "coverage.cobertura.xml").write_text('<coverage/>', encoding="utf-8")
            result = subprocess.run([sys.executable, str(Path(__file__).with_name("check_coverage.py")), "80", directory, "Lib"], capture_output=True, text=True)
            self.assertNotEqual(0, result.returncode)


if __name__ == "__main__":
    unittest.main()
