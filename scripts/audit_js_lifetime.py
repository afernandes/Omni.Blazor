"""Inventory direct lifetime signals. Review owners manually, especially shared modules."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1] / "src/Omni.Blazor"
components = sorted((root / "Components").rglob("*.razor"))
owners = modules = 0
for component in components:
    source = "\n".join(
        part.read_text(encoding="utf-8")
        for part in component.parent.glob(component.stem + ".*")
        if part.suffix in (".cs", ".razor")
    )
    owns = re.search(r"DotNetObjectReference|IJSObjectReference|Registration|\w+\.\w+\s*\+=\s*[A-Z]", source)
    if owns or re.search(r"JsModule|JSInterop|InvokeVoidAsync|InteropService", source):
        owners += bool(owns)
        modules += 1
        print(component.relative_to(root), "owner" if owns else "interop",
              "dispose" if "Dispose" in source else "review")
print(f"razor={len(components)} direct={modules} owners={owners}")
print("module add remove abort observe unobserve disconnect")
for script in sorted((root / "wwwroot/js").rglob("*.js")):
    source = script.read_text(encoding="utf-8")
    calls = ("addEventListener", "removeEventListener", "abort", "observe", "unobserve", "disconnect")
    print(script.name, *(len(re.findall(r"\." + call + r"\s*\(", source)) for call in calls))
