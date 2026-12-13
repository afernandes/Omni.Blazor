"""Build a component-level review queue. Automated results never imply manual approval."""
import argparse
import json
from pathlib import Path

CHECKS = {
    "color-contrast": "Compare foreground with actual layered backgrounds, including hover and focus.",
    "aria-valid-attr-value": "Check target IDs after opening and closing dynamic controls.",
    "th-has-data-cells": "Check header associations while scrolling, grouping and hiding columns.",
    "target-size": "Measure the active hit area and spacing with touch input.",
    "aria-prohibited-attr": "Inspect the computed role and announced state in the accessibility tree.",
    "form-field-multiple-labels": "Check that each control has a single unambiguous accessible name.",
}


def matrix(scan, reference):
    if not scan or not set(reference).issubset(scan):
        raise ValueError("Missing routes")
    rows = []
    for route, result in sorted(scan.items()):
        if "error" in result or not result["catalog"]:
            raise ValueError(f"Incomplete scan for {route}")
        previous = reference.get(route, {}).get("review", [])
        rules = set(result["requiresReview"])
        evidence = {item["id"]: item for item in result["reviewEvidence"]}
        if set(evidence) != rules:
            raise ValueError(f"Missing review evidence for {route}")
        for rule, item in evidence.items():
            if "observations" in item and (len(item["observations"]) != item["count"]
                                           or not all(item["observations"])):
                raise ValueError(f"Incomplete observations for {route} {rule}")
        for component in result["catalog"]:
            rows.append(dict(component=component, route=route,
                             automatic="failed" if result["violations"] else "passed",
                             manual="pending", resolved=sorted(set(previous) - rules),
                             review=[dict(**evidence[rule], check=CHECKS.get(rule, "Inspect manually."))
                                     for rule in sorted(rules)]))
    return rows


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("scan", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    baseline = Path("docs/auditoria/evidencias/evolucao/acessibilidade.json")
    report = matrix(json.loads(args.scan.read_bytes()), json.loads(baseline.read_bytes())["routes"])
    args.output.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(len(report), "components,", len({row["route"] for row in report if row["review"]}), "routes needing review")
