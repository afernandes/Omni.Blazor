from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from smoke_packages import package_version


class OptionalPackageTests(unittest.TestCase):
    def test_version_same_build_requires_each_extension(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            version = "1.0.0-alpha.1"
            for name in ("Omni.Blazor", "Omni.Localization", "Omni.Localization.Json",
                         "Omni.Localization.Po", "Omni.Blazor.Ai", "Omni.Blazor.Mcp",
                         "Omni.Blazor.Spreadsheet", "Omni.Blazor.Reporting"):
                (folder / f"AndersonN.{name}.{version}.nupkg").touch()
            self.assertEqual(version, package_version(folder, version))
            for name in ("Spreadsheet", "Reporting"):
                package = folder / f"AndersonN.Omni.Blazor.{name}.{version}.nupkg"
                package.unlink()
                with self.assertRaisesRegex(RuntimeError, name):
                    package_version(folder, version)
                package.touch()
