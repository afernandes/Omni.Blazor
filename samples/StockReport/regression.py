"""Run with Python, PyMuPDF, .NET 10 and a sibling OmniReport checkout."""
import subprocess
import tempfile
from zipfile import ZipFile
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
        for extension in (".csv", ".xlsx", ".html"):
            exported = output.with_suffix(extension)
            subprocess.run([*command[:-1], str(exported)], check=True)
            if exported.stat().st_size == 0:
                raise AssertionError(f"Empty {extension}")
            if extension == ".xlsx":
                with ZipFile(exported) as workbook:
                    if "xl/workbook.xml" not in workbook.namelist():
                        raise AssertionError("Missing workbook")
            elif extension == ".csv" and b"Produto 001" not in exported.read_bytes():
                raise AssertionError("Missing CSV product")
            elif extension == ".html" and b"<svg" not in exported.read_bytes():
                raise AssertionError("Missing HTML page")
        if subprocess.run(command).returncode != 1:
            raise AssertionError("Existing PDF accepted")


if __name__ == "__main__":
    verify()
