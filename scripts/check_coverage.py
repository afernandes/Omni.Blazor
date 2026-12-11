#!/usr/bin/env python3
"""Fail the build if any target assembly's line coverage is below a threshold.

Usage: check_coverage.py <min_percent> <coverage_dir> <assembly> [<assembly> ...]

Reads every coverage.cobertura.xml under <coverage_dir>. An assembly can be
instrumented by more than one test project, so coverage is merged by source
file and line number. A line covered by any report is covered in the union.
Prints a per-assembly summary and exits
non-zero if any is below the threshold.
"""
import glob
import os
import posixpath
import sys
import xml.etree.ElementTree as ET


def main() -> int:
    if len(sys.argv) < 4:
        print("Usage: check_coverage.py <min_percent> <coverage_dir> <assembly> [<assembly> ...]", file=sys.stderr)
        return 1
    threshold = float(sys.argv[1])
    cov_dir = sys.argv[2]
    targets = sys.argv[3:]

    files = glob.glob(f"{cov_dir}/**/coverage.cobertura.xml", recursive=True)
    if not files:
        print(f"::error::no coverage.cobertura.xml found under '{cov_dir}'")
        return 1

    merged: dict[str, dict[tuple[str, int], bool]] = {}
    for path in files:
        root = ET.parse(path).getroot()
        sources = [source.text.replace("\\", "/") for source in root.findall("sources/source") if source.text]
        for pkg in root.iter("package"):
            name = pkg.get("name")
            if name not in targets:
                continue
            assembly = merged.setdefault(name, {})
            for cls in pkg.findall("classes/class"):
                filename = cls.get("filename", "").replace("\\", "/")
                if not filename:
                    raise ValueError(f"Class without source filename in {path}")
                if sources and not posixpath.isabs(filename) and not (len(filename) > 1 and filename[1] == ":"):
                    candidates = [posixpath.normpath(posixpath.join(source, filename)) for source in sources]
                    existing = [candidate for candidate in candidates if os.path.isfile(candidate)]
                    if len(candidates) > 1 and len(existing) != 1:
                        raise ValueError(f"Ambiguous source filename {filename} in {path}")
                    filename = existing[0] if existing else candidates[0]
                filename = posixpath.normpath(filename)
                # Method entries repeat lines also present in class/lines.
                for line in cls.findall("lines/line"):
                    identity = (filename, int(line.get("number")))
                    covered = int(line.get("hits", "0")) > 0
                    assembly[identity] = assembly.get(identity, False) or covered

    ok = True
    for name in targets:
        if name not in merged or not merged[name]:
            print(f"::error::no coverage found for assembly '{name}'")
            ok = False
            continue
        covered, total = sum(merged[name].values()), len(merged[name])
        pct = 100.0 * covered / total
        if pct >= threshold:
            print(f"OK   {name}: {pct:.2f}% ({covered}/{total})  [min {threshold}%]")
        else:
            print(f"FAIL {name}: {pct:.2f}% ({covered}/{total})  [min {threshold}%]")
            print(f"::error::{name} line coverage {pct:.2f}% is below the {threshold}% minimum")
            ok = False

    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
