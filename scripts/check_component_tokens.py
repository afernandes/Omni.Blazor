"""Check contracted Omni theme tokens referenced by isolated component styles."""
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "src/Omni.Blazor"
DECLARATION = re.compile(r"(--omni-[\w-]+)\s*:")
REFERENCE = re.compile(r"var\(\s*(--omni-[\w-]+)\s*\)")
COMMENT = re.compile(r"/\*.*?\*/", re.S)


def undefined_references(css, theme):
    css = COMMENT.sub(lambda m: "\n" * m.group().count("\n"), css)
    local = set(DECLARATION.findall(css))
    for match in REFERENCE.finditer(css):
        if match[1] not in theme and match[1] not in local:
            yield css.count("\n", 0, match.start()) + 1, match[1]


def main():
    tokens = (ROOT / "Themes/_tokens.scss").read_text(encoding="utf-8")
    theme = set(DECLARATION.findall(COMMENT.sub("", tokens)))
    errors = [
        f"{file.relative_to(ROOT.parent)}:{line}: {name}"
        for package in (ROOT, ROOT.parent / "Omni.Blazor.Spreadsheet", ROOT.parent / "Omni.Blazor.Reporting")
        for file in sorted((package / "Components").rglob("*.razor.css"))
        for line, name in undefined_references(file.read_text(encoding="utf-8"), theme)
    ]
    for error in errors:
        print(error)
    return int(bool(errors))


if __name__ == "__main__":
    raise SystemExit(main())
