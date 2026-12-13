"""Run with Python, PyMuPDF, .NET 10 and a sibling OmniReport checkout."""
import subprocess
import tempfile
from pathlib import Path

import pymupdf


def verify():
    project = Path(__file__).resolve().parent
    subprocess.run(["dotnet", "build", str(project)], check=True)
    with tempfile.TemporaryDirectory() as directory:
        source = Path(directory) / "omni-estoque.tsv"
        output = source.with_suffix(".pdf")
        command = ["dotnet", "run", "--no-build", "--project", str(project), "--", str(source), str(output)]
        lines = ["Produto\tTotal"] + [f"Produto {i:03}\t{i}" for i in range(1, 121)]
        source.write_text("\n".join(lines[:-1] + ["Produto 120\t-1"]), encoding="utf-8")
        if subprocess.run(command).returncode != 2 or output.exists():
            raise AssertionError("Invalid quantity accepted")
        source.write_text("\n".join(lines), encoding="utf-8")
        subprocess.run(command, check=True)
        with pymupdf.open(output) as document:
            text = "\n".join(page.get_text() for page in document)
            if len(document) < 2 or "Total: 7260" not in text:
                raise AssertionError("Incorrect pagination or total")
            for row in range(1, 121):
                if text.count(f"Produto {row:03}") != 1:
                    raise AssertionError(f"Missing or duplicate row {row}")
        if subprocess.run(command).returncode != 1:
            raise AssertionError("Existing PDF accepted")


if __name__ == "__main__":
    verify()
