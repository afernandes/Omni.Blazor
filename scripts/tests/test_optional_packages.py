from pathlib import Path
import sys
import tempfile
import unittest
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from smoke_packages import package_version, verify_grid_readme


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

    def test_verify_grid_readme_missing_or_mismatched_rejects_package(self):
        with tempfile.TemporaryDirectory() as temp:
            package = Path(temp) / "sample.nupkg"
            for body in (None, "Unrelated", "# AndersonN.Omni.Blazor.Reporting"):
                with self.subTest(body=body):
                    name = "AndersonN.Omni.Blazor.Reporting"
                    with ZipFile(package, "w") as archive:
                        archive.writestr(f"{name}.nuspec",
                                         "<package><metadata><readme>README.md</readme></metadata></package>")
                        if body:
                            archive.writestr("README.md", body)
                    if body and name in body:
                        verify_grid_readme(package, name)
                    else:
                        with self.assertRaisesRegex(RuntimeError, "README"):
                            verify_grid_readme(package, name)
