#!/usr/bin/env python3
"""Guard the Omni.Templates gallery against copy-paste drift.

The gallery composes examples from the rendered Razor and its code-behind.
The copied body must not depend on the host stylesheet. AppShell has two
routes that both expose the same shared component.
Usage: python scripts/check_template_code.py
Exit code 0 when clean, 1 on the first violation found.
"""
import pathlib
import re
import sys

REPO = pathlib.Path(__file__).resolve().parent.parent
OMNI_CSS = REPO / "src/Omni.Blazor/wwwroot/css/omni.css"
TPL_CSS = REPO / "src/Omni.Templates/Omni.Templates/wwwroot/css/templates.css"
TPL_SCSS = REPO / "src/Omni.Templates/Omni.Templates/Themes/templates.scss"
TEMPLATES = REPO / "src/Omni.Templates/Omni.Templates/Pages"

# Blazor/utility classes applied by components at runtime rather than authored in CSS.
IGNORE = {"active", "disabled", "selected", "open", "show", "hide"}


def classes_in(path: pathlib.Path) -> set[str]:
    if not path.exists():
        return set()
    return set(re.findall(r"\.([a-zA-Z][\w-]*)", path.read_text(encoding="utf-8")))


def main() -> int:
    if not OMNI_CSS.exists():
        print(f"::error::{OMNI_CSS} not found — build the library first "
              "(dotnet build src/Omni.Blazor/Omni.Blazor.csproj)")
        return 1

    shipped = classes_in(OMNI_CSS)
    gallery = classes_in(TPL_CSS) | classes_in(TPL_SCSS)

    violations: list[str] = []
    for f in sorted(TEMPLATES.rglob("*.razor")):
        src = f.read_text(encoding="utf-8")
        rel = f.relative_to(REPO).as_posix()

        # Inspect the actual copyable body, excluding gallery-only wrappers.
        preview = re.search(r"<TemplateDoc\b[^>]*>(.*?)</TemplateDoc>", src, re.S)
        if preview:
            if f'SourceName="@nameof({f.stem})"' not in src or "private const string _code" in src:
                violations.append(f"{rel}: the code panel must use the compiled template source")
            body = preview.group(1)
            if f.stem == "AppShellTemplate":
                body = (TEMPLATES.parent / "Shared/AppShell.razor").read_text(encoding="utf-8")
            for match in re.finditer(r'\b(?:class|Class)="([^"@]*)"', body):
                for cls in match.group(1).split():
                    if cls not in shipped and cls not in IGNORE:
                        violations.append(f"{rel}: copied class '{cls}' does not ship in omni.css")

        live = src
        for m in re.finditer(r'(?:class|Class)="([^"@]*)"', live):
            for cls in m.group(1).split():
                if cls not in shipped and cls not in gallery and cls not in IGNORE:
                    violations.append(
                        f"{rel}: live markup uses '{cls}', which is defined nowhere "
                        "(neither omni.css nor templates.scss).")

    if violations:
        for v in sorted(set(violations)):
            print(f"::error::{v}")
        print(f"\nFAIL {len(set(violations))} template drift violation(s)")
        return 1

    print("OK  templates: copyable code and live markup only use shipped CSS classes")
    return 0


if __name__ == "__main__":
    sys.exit(main())
