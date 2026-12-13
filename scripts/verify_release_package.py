"""Check the base package before publication without installing or executing it."""
import argparse
import hashlib
import json
from pathlib import Path
from xml.etree import ElementTree
from zipfile import ZipFile


PACKAGE = "AndersonN.Omni.Blazor"
REQUIRED = (
    "lib/net10.0/Omni.Blazor.dll",
    "staticwebassets/css/omni.css",
    "staticwebassets/js/modules/omni-inputs.js",
    "staticwebassets/js/modules/omni-overlay.js",
)


def verify(package, version):
    if package.name != f"{PACKAGE}.{version}.nupkg":
        raise ValueError("Package filename and expected version differ")
    with ZipFile(package) as archive:
        names = archive.namelist()
        if len(set(names)) != len(names) or archive.testzip() is not None:
            raise ValueError("Corrupt or duplicate package entries")
        specification = f"{PACKAGE}.nuspec"
        if [name for name in names if name.endswith(".nuspec")] != [specification]:
            raise ValueError("Unexpected package specification")
        root = ElementTree.fromstring(archive.read(specification))
        if (root.findtext("{*}metadata/{*}id") != PACKAGE or
                root.findtext("{*}metadata/{*}version") != version):
            raise ValueError("Package identity does not match the release")
        sizes = {name: archive.getinfo(name).file_size if name in names else 0 for name in REQUIRED}
        missing = [name for name, size in sizes.items() if not size]
        if missing:
            raise ValueError(f"Missing or empty assets: {missing}")
    return {"package": package.name, "sha256": hashlib.sha256(package.read_bytes()).hexdigest(), "sizes": sizes}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("package", type=Path)
    parser.add_argument("version")
    args = parser.parse_args()
    print(json.dumps(verify(args.package, args.version), indent=2))
