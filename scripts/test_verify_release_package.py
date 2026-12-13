import tempfile
import unittest
from pathlib import Path
from zipfile import ZipFile

from verify_release_package import PACKAGE, REQUIRED, verify


class ReleasePackageTests(unittest.TestCase):
    def test_package_requires_consistent_metadata_and_nonempty_assets(self):
        with tempfile.TemporaryDirectory() as directory:
            package = Path(directory) / f"{PACKAGE}.1.0.0.nupkg"

            def build(identity=PACKAGE, version="1.0.0", empty=None, omit=None):
                with ZipFile(package, "w") as archive:
                    archive.writestr(f"{PACKAGE}.nuspec",
                                     f'<package xmlns="urn:nuget"><metadata><id>{identity}</id>'
                                     f'<version>{version}</version></metadata></package>')
                    for name in REQUIRED:
                        if name != omit:
                            archive.writestr(name, b"" if name == empty else b"asset")

            build()
            self.assertEqual(4, len(verify(package, "1.0.0")["sizes"]))
            for invalid in (dict(identity="Other"), dict(version="1.0.1"),
                            dict(omit=REQUIRED[0]), dict(empty=REQUIRED[-1])):
                build(**invalid)
                with self.assertRaises(ValueError):
                    verify(package, "1.0.0")
