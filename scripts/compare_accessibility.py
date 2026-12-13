"""Produce a per-route accessibility inventory without copying dynamic DOM identifiers."""
import argparse
import json
from pathlib import Path


def compare(before, after):
    if not before or before.keys() != after.keys():
        raise ValueError("The two scans must cover the same nonempty set of routes.")
    changes = {}
    for path in sorted(before):
        initial, current = before[path], after[path]
        if "error" in initial or "error" in current:
            raise ValueError(f"Incomplete measurement for {path}")
        if initial["engine"] != current["engine"] or initial["catalog"] != current["catalog"]:
            raise ValueError(f"Different axe version or catalog for {path}")
        previous = {rule["id"]: rule["count"] for rule in initial["violations"]}
        latest = {rule["id"]: rule["count"] for rule in current["violations"]}
        changes[path] = {
            "components": current["catalog"],
            "before": previous,
            "after": latest,
            "review": current["requiresReview"],
            "increased": [key for key in latest if latest[key] > previous.get(key, 0)],
        }
    return changes


def restore_reference(report):
    return {
        path: {
            "catalog": row["components"],
            "engine": report["summary"]["engine"],
            "violations": [{"id": key, "count": count} for key, count in row["after"].items()],
        }
        for path, row in report["routes"].items()
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--require-clean", action="store_true", help="Fail on every remaining violation, even if present in the reference.")
    args = parser.parse_args()
    before = json.loads(args.before.read_text(encoding="utf-8"))
    if "summary" in before and "routes" in before:
        before = restore_reference(before)
    after = json.loads(args.after.read_text(encoding="utf-8"))
    routes = compare(before, after)
    summary = {"engine": next(iter(after.values()))["engine"], "routes": len(routes)}
    for phase in ("before", "after"):
        summary[phase] = {
            "affected_routes": sum(bool(r[phase]) for r in routes.values()),
            "rule_node_pairs": sum(sum(r[phase].values()) for r in routes.values()),
        }
    print(json.dumps(summary))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps({"summary": summary, "routes": routes}, indent=2) + "\n", encoding="utf-8")
    failures = 0
    for path, row in routes.items():
        for rule in row["after"] if args.require_clean else row["increased"]:
            print(f"{path} {rule}: {row['before'].get(rule, 0)} -> {row['after'][rule]}")
            failures += 1
    return int(failures > 0)


if __name__ == "__main__":
    raise SystemExit(main())
