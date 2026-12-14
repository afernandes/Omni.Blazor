"""Gate published Playground coverage and surface outstanding accessibility reviews."""
import argparse
import json
import re
from pathlib import Path


def summarize(catalog, coverage, examples, audit, pending, reflow):
    if not coverage or not examples or not examples <= coverage.keys() or not coverage.keys() <= catalog:
        raise ValueError("Missing or inconsistent Playground coverage")
    if not audit or not reflow or any(row.get("error") or row["violations"] for row in audit.values()):
        raise ValueError("Incomplete audit or confirmed violation")
    unresolved = {route: sorted(row["requiresReview"]) for route, row in sorted(audit.items())
                  if row["requiresReview"]}
    return {
        "catalog": len(catalog),
        "direct": len(coverage),
        "onDemand": len(catalog - coverage.keys()),
        "examples": sorted(examples),
        "specialized": {name: row["specialized"] for name, row in sorted(coverage.items())
                        if row.get("specialized")},
        "members": sum(row["members"] for row in coverage.values()),
        "automaticEditors": sum(row["editors"] for row in coverage.values()),
        "routes": len(audit),
        "reflow": len(reflow),
        "requiresReview": unresolved,
        "reviewedRoutes": sorted(pending),
        "humanReview": "pending",
    }


def preview_backlog(components, coverage, reference):
    catalog = {item["name"]: item for item in components}
    if len(catalog) != len(components) or not coverage.keys() <= catalog.keys():
        raise ValueError("Inconsistent component identities")
    remaining = {}
    for name in sorted(catalog.keys() - coverage.keys()):
        item = catalog[name]
        route = item.get("showcaseRoute")
        if not route or not route.startswith("/") or route.startswith("//"):
            raise ValueError(f"Missing local showcase route for {name}")
        remaining.setdefault(item["category"], {})[name] = route
    return {
        "byCategory": dict(sorted(remaining.items())),
        "addedSince107": sorted(coverage.keys() - reference.keys()),
        "lostSince107": sorted(reference.keys() - coverage.keys()),
    }


def verify_touch(report, routes):
    if not report or set(report) != set(routes):
        raise ValueError("Missing or unexpected routes in emulated touch audit")
    for route, row in report.items():
        if row.get("error") or row.get("violations") != []:
            raise ValueError(f"Incomplete emulated touch audit or violation on {route}")
    return sorted(report)


def dynamic_states(report):
    if not report or any(result != [] for result in report.values()):
        raise ValueError("Missing dynamic audit or confirmed violation")
    return sorted(report)


def regressions(baseline, current, coverage, previous):
    issues = []
    for key in ("direct", "members", "automaticEditors", "routes", "reflow"):
        if current[key] < baseline[key]:
            issues.append(f"{key} decreased")
    for key in ("examples", "reviewedRoutes", "states"):
        issues.extend(f"Missing {name}" for name in sorted(set(baseline.get(key, [])) - set(current.get(key, []))))
    for route, rules in current["requiresReview"].items():
        previous_rules = baseline["requiresReview"].get(route, [])
        issues.extend(f"New review {route} {rule}" for rule in rules if rule not in previous_rules)
    for name, editors in baseline["specialized"].items():
        if not set(editors) <= set(current["specialized"].get(name, [])):
            issues.append(f"Missing specialized editor for {name}")
    for name, row in previous.items():
        if name not in coverage or coverage[name]["editors"] < row["editors"]:
            issues.append(f"Reduced editor coverage for {name}")
    return issues


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def missing_review_steps(checklist, routes):
    documented = set(re.findall(r"^\| `(/showcase/[^|`]+)` \|", checklist, re.MULTILINE))
    return sorted(set(routes) - documented)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("reports", type=Path)
    folder = parser.parse_args().reports
    root = Path(__file__).resolve().parents[1]
    samples = root / "src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/Foundations/Examples"
    examples = {"Omni" + f.name.removesuffix("Example.razor") for f in samples.glob("*Example.razor")
                if f.with_suffix(".razor.cs").is_file()}
    components = read(root / "docs/components.json")["components"]
    catalog = {component["name"] for component in components}
    coverage = read(folder / "playground.coverage.json")
    current = summarize(catalog, coverage, examples, read(folder / "axe.json"),
                        read(folder / "pending.json"), read(folder / "reflow.json"))
    current["emulatedTouch"] = verify_touch(read(folder / "touch.json"), current["reviewedRoutes"])
    current["states"] = dynamic_states(read(folder / "playground.states.json"))
    baseline = root / "docs/auditoria/evidencias/evolucao"
    current["backlog"] = preview_backlog(components, coverage, read(baseline / "playground-107.json"))
    output = json.dumps(current, indent=2) + "\n"
    (folder / "summary.json").write_text(output, encoding="utf-8")
    print(output)
    issues = regressions(read(baseline / "resumo-120.json"), current, coverage,
                         read(baseline / "playground-120.json"))
    checklist = (root / "docs/auditoria/95-homologacao-assistiva.md").read_text(encoding="utf-8")
    issues.extend(f"Missing manual review steps for {route}"
                  for route in missing_review_steps(checklist, current["requiresReview"]))
    if issues:
        raise SystemExit("\n".join(issues))


if __name__ == "__main__":
    main()
