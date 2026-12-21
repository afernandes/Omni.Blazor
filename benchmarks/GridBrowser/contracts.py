"""Compare documented feature entry points, without inferring behavioral parity."""
import json
import os
from pathlib import Path
import xml.etree.ElementTree as ET


VERSION = "13.8.1"
ROOT = Path(__file__).resolve().parents[2]
CACHE = Path(os.getenv("NUGET_PACKAGES") or Path.home() / ".nuget/packages")
FEATURES = [
    ("DataGrid", "RadzenDataGrid`1", "AllowColumnVirtualization AllowVirtualization Settings AllowColumnPicking",
     "OmniDataGrid", "VirtualizeColumns Virtualize RemoteVirtualize ViewState PersonalViews AllowColumnVisibility DataProvider"),
    ("ColumnFilters", "RadzenDataGrid`1", "LoadColumnFilterData",
     "OmniDataGridColumn", "DistinctFilter FilterOptionsProvider FilterCountsProvider ShowFilterCounts"),
    ("Hierarchy", "RadzenDataGrid`1", "LoadChildData ShowExpandColumn",
     "OmniTreeGrid", "ChildrenProvider ExpandedKeys MaxConcurrentLoads MaxCachedNodes"),
    ("Pivot", "RadzenPivotDataGrid`1", "AllowDrillDown AllowFieldsPicking ShowRowsTotals ShowColumnsTotals",
     "OmniPivotGrid", "AllowDrillDown AllowConfiguration ShowRowTotals ShowColumnTotals AggregateProvider ShowChart"),
    ("Spreadsheet", "RadzenSpreadsheet", "ShowToolbar ShowFormulaBar AllowEditing AllowCellFormatting AllowCharts AllowDataValidation",
     "OmniSpreadsheet", "Book FrozenColumns FrozenRows Height Changed"),
]


def verify(available, selected):
    missing = set(selected.split()) - available
    if missing:
        raise ValueError(f"Missing documented members: {sorted(missing)}")
    return selected.split()


def compare():
    xml = CACHE / "radzen.blazor" / VERSION / "lib/net10.0/Radzen.Blazor.xml"
    members = {node.attrib["name"] for node in ET.parse(xml).iter("member")}
    manifest = json.loads((ROOT / "docs/components.json").read_text(encoding="utf-8-sig"))
    components = {item["name"]: item for item in manifest["components"]}
    result = {"radzenVersion": VERSION, "features": {}}
    for feature, radzen, props, omni, params in FEATURES:
        prefix = "P:Radzen.Blazor." + radzen + "."
        properties = {name[len(prefix):] for name in members if name.startswith(prefix)}
        parameters = {p["name"] for group in ("parameters", "events", "slots")
                      for p in components[omni].get(group, [])}
        result["features"][feature] = {
            radzen: verify(properties, props),
            omni: verify(parameters, params),
        }
    return result


if __name__ == "__main__":
    print(json.dumps(compare(), indent=2))
